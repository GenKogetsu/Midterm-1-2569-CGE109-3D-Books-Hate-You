using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Kogetsu.Library.Editor;

internal static class TransformOperations
{
    internal const string MeshFolder = "Assets/KogetsuGenerated/TransformTools";

    internal static bool CanEdit(Transform target, out string reason)
    {
        reason = null;
        if (!target || EditorUtility.IsPersistent(target) || !target.gameObject.scene.IsValid())
            reason = "Select a scene GameObject, not a Project asset.";
        else if (EditorApplication.isPlayingOrWillChangePlaymode)
            reason = "Transform tools are available in Edit Mode only.";
        else if (target is RectTransform)
            reason = "Select a 3D Transform, not a RectTransform.";
        else if (target.GetComponentInChildren<SkinnedMeshRenderer>(true) ||
                 target.GetComponentInChildren<Animator>(true) || target.GetComponentInChildren<Animation>(true))
            reason = "Rigged/animated hierarchies are protected. Edit their pivot in Maya/Blender.";
        else if (Mathf.Abs(target.localToWorldMatrix.determinant) < 0.000001f)
            reason = "The object or its parent has zero scale.";
        else
        {
            foreach (var component in target.GetComponents<Component>())
            {
                if (!component || component is Transform || component is MeshFilter || component is MeshRenderer ||
                    component is MeshCollider || component is BoxCollider || component is SphereCollider ||
                    component is CapsuleCollider || component is MonoBehaviour) continue;
                reason = $"{component.GetType().Name} on the selected object cannot be compensated safely. Select a parent containing this object instead.";
                break;
            }
        }
        return reason == null;
    }

    internal static bool MovePivot(Transform target, Vector3 worldPosition, out string error)
    {
        if (!CanEdit(target, out error)) return false;
        return Apply(target, target.parent ? target.parent.InverseTransformPoint(worldPosition) : worldPosition,
            target.localRotation, target.localScale, "Move Pivot", out error);
    }

    internal static bool Freeze(Transform target, out string error) =>
        Apply(target, Vector3.zero, Quaternion.identity, Vector3.one, "Freeze Transform", out error);

    private static bool Apply(Transform target, Vector3 position, Quaternion rotation, Vector3 scale,
        string label, out string error)
    {
        if (!CanEdit(target, out error)) return false;
        var oldLocal = Matrix4x4.TRS(target.localPosition, target.localRotation, target.localScale);
        var delta = Matrix4x4.TRS(position, rotation, scale).inverse * oldLocal;
        if (Approximately(delta, Matrix4x4.identity)) return true;
        var meshes = new Dictionary<Mesh, Mesh>();
        var children = new List<(Transform target, Vector3 p, Quaternion r, Vector3 s)>();
        var paths = new List<string>();
        var touched = new List<Object> { target };
        var group = -1;
        try
        {
            // Validate the entire operation before any scene or asset mutation.
            foreach (Transform child in target)
            {
                var childMatrix = delta * Matrix4x4.TRS(child.localPosition, child.localRotation, child.localScale);
                if (!TransformMeshUtility.TryTRS(childMatrix, out var p, out var r, out var s))
                    throw new InvalidOperationException($"'{child.name}' would acquire shear. Freeze its rotation/scale in the modelling application first.");
                children.Add((child, p, r, s));
                touched.Add(child);
            }
            var filter = target.GetComponent<MeshFilter>();
            var colliders = target.GetComponents<Collider>();
            if (filter && filter.sharedMesh) meshes.Add(filter.sharedMesh, null);
            foreach (var collider in colliders)
            {
                ValidateCollider(collider, delta);
                if (collider is MeshCollider mc && mc.sharedMesh && !meshes.ContainsKey(mc.sharedMesh))
                    meshes.Add(mc.sharedMesh, null);
                touched.Add(collider);
            }
            if (filter) touched.Add(filter);
            foreach (var source in new List<Mesh>(meshes.Keys)) meshes[source] = TransformMeshUtility.Bake(source, delta);

            Undo.IncrementCurrentGroup();
            group = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName(label);
            Undo.RecordObjects(touched.ToArray(), label);
            if (meshes.Count > 0)
            {
                EnsureFolder();
                foreach (var mesh in meshes.Values)
                {
                    var path = AssetDatabase.GenerateUniqueAssetPath(MeshFolder + "/Mesh_" + Guid.NewGuid().ToString("N") + ".asset");
                    paths.Add(path);
                    AssetDatabase.CreateAsset(mesh, path);
                }
            }
            target.SetLocalPositionAndRotation(position, rotation);
            target.localScale = scale;
            foreach (var child in children)
            {
                child.target.SetLocalPositionAndRotation(child.p, child.r);
                child.target.localScale = child.s;
            }
            if (filter && filter.sharedMesh) filter.sharedMesh = meshes[filter.sharedMesh];
            foreach (var collider in colliders) ApplyCollider(collider, delta, meshes);
            foreach (var obj in touched)
            {
                EditorUtility.SetDirty(obj);
                if (PrefabUtility.IsPartOfPrefabInstance(obj)) PrefabUtility.RecordPrefabInstancePropertyModifications(obj);
            }
            Undo.FlushUndoRecordObjects();
            Undo.CollapseUndoOperations(group);
            EditorSceneManager.MarkSceneDirty(target.gameObject.scene);
            foreach (var mesh in meshes.Values) AssetDatabase.SaveAssetIfDirty(mesh);
            error = null;
            return true;
        }
        catch (Exception exception)
        {
            if (group >= 0) Undo.RevertAllDownToGroup(group);
            foreach (var path in paths) AssetDatabase.DeleteAsset(path);
            foreach (var mesh in meshes.Values)
                if (mesh && !EditorUtility.IsPersistent(mesh)) Object.DestroyImmediate(mesh);
            error = exception.Message;
            return false;
        }
    }

    private static void EnsureFolder()
    {
        if (!AssetDatabase.IsValidFolder("Assets/KogetsuGenerated")) AssetDatabase.CreateFolder("Assets", "KogetsuGenerated");
        if (!AssetDatabase.IsValidFolder(MeshFolder)) AssetDatabase.CreateFolder("Assets/KogetsuGenerated", "TransformTools");
    }

    private static Vector3 Abs(Vector3 value) => new(Mathf.Abs(value.x), Mathf.Abs(value.y), Mathf.Abs(value.z));

    private static bool AxisAligned(Matrix4x4 delta)
    {
        for (var col = 0; col < 3; col++)
        {
            var count = 0;
            for (var row = 0; row < 3; row++) if (Mathf.Abs(delta[row, col]) > 0.00001f) count++;
            if (count != 1) return false;
        }
        return true;
    }

    private static void ValidateCollider(Collider collider, Matrix4x4 delta)
    {
        if (collider is MeshCollider) return;
        var axisAligned = AxisAligned(delta);
        var x = ((Vector3)delta.GetColumn(0)).magnitude;
        var y = ((Vector3)delta.GetColumn(1)).magnitude;
        var z = ((Vector3)delta.GetColumn(2)).magnitude;
        if (collider is BoxCollider && axisAligned) return;
        if (collider is SphereCollider && Mathf.Abs(x - y) < 0.0001f && Mathf.Abs(x - z) < 0.0001f) return;
        if (collider is CapsuleCollider capsule && axisAligned)
        {
            var sizes = new Vector3(x, y, z);
            if (Mathf.Abs(sizes[(capsule.direction + 1) % 3] - sizes[(capsule.direction + 2) % 3]) < 0.0001f) return;
        }
        throw new InvalidOperationException($"{collider.GetType().Name} cannot preserve this rotation/scale exactly. Keep the collider on a child, or use a MeshCollider. Nothing was changed.");
    }

    private static void ApplyCollider(Collider collider, Matrix4x4 delta, Dictionary<Mesh, Mesh> meshes)
    {
        if (collider is MeshCollider mc)
        {
            if (mc.sharedMesh) mc.sharedMesh = meshes[mc.sharedMesh];
        }
        else if (collider is BoxCollider box)
        {
            box.center = delta.MultiplyPoint3x4(box.center);
            var size = box.size;
            box.size = Abs(delta.MultiplyVector(Vector3.right * size.x)) +
                       Abs(delta.MultiplyVector(Vector3.up * size.y)) + Abs(delta.MultiplyVector(Vector3.forward * size.z));
        }
        else if (collider is SphereCollider sphere)
        {
            sphere.center = delta.MultiplyPoint3x4(sphere.center);
            sphere.radius *= ((Vector3)delta.GetColumn(0)).magnitude;
        }
        else if (collider is CapsuleCollider capsule)
        {
            capsule.center = delta.MultiplyPoint3x4(capsule.center);
            var oldAxis = capsule.direction;
            var axis = Abs(delta.GetColumn(oldAxis));
            capsule.direction = axis.x > axis.y && axis.x > axis.z ? 0 : axis.y > axis.z ? 1 : 2;
            capsule.height *= ((Vector3)delta.GetColumn(oldAxis)).magnitude;
            capsule.radius *= ((Vector3)delta.GetColumn((oldAxis + 1) % 3)).magnitude;
        }
    }

    private static bool Approximately(Matrix4x4 a, Matrix4x4 b)
    {
        for (var i = 0; i < 16; i++) if (Mathf.Abs(a[i] - b[i]) > 0.000001f) return false;
        return true;
    }
}
