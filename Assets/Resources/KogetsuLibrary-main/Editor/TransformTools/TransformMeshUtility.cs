using System;
using Unity.Collections;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Kogetsu.Library.Editor;

internal static class TransformMeshUtility
{
    internal static Vector3[] ReadVertices(Mesh mesh)
    {
        using var data = MeshUtility.AcquireReadOnlyMeshData(mesh);
        using var vertices = new NativeArray<Vector3>(data[0].vertexCount, Allocator.Temp);
        data[0].GetVertices(vertices);
        return vertices.ToArray();
    }

    internal static Mesh Bake(Mesh source, Matrix4x4 delta)
    {
        if (source.blendShapeCount != 0)
            throw new InvalidOperationException("Blend shapes are not supported. Edit the pivot in the modelling application.");

        var mesh = new Mesh { name = source.name + "_Transform" };
        try
        {
            // Editor snapshots also work when an imported mesh has Read/Write disabled.
            using (var read = MeshUtility.AcquireReadOnlyMeshData(source))
            {
                var write = Mesh.AllocateWritableMeshData(1);
                try
                {
                    var src = read[0];
                    var dst = write[0];
                    dst.SetVertexBufferParams(src.vertexCount, source.GetVertexAttributes());
                    for (var stream = 0; stream < source.vertexBufferCount; stream++)
                        src.GetVertexData<byte>(stream).CopyTo(dst.GetVertexData<byte>(stream));
                    var indexCount = source.indexFormat == IndexFormat.UInt16
                        ? src.GetIndexData<ushort>().Length : src.GetIndexData<uint>().Length;
                    dst.SetIndexBufferParams(indexCount, source.indexFormat);
                    if (source.indexFormat == IndexFormat.UInt16)
                        src.GetIndexData<ushort>().CopyTo(dst.GetIndexData<ushort>());
                    else src.GetIndexData<uint>().CopyTo(dst.GetIndexData<uint>());
                    dst.subMeshCount = src.subMeshCount;
                    for (var i = 0; i < src.subMeshCount; i++) dst.SetSubMesh(i, src.GetSubMesh(i));
                }
                catch { write.Dispose(); throw; }
                Mesh.ApplyAndDisposeWritableMeshData(write, mesh);
            }

            var vertices = mesh.vertices;
            for (var i = 0; i < vertices.Length; i++) vertices[i] = delta.MultiplyPoint3x4(vertices[i]);
            mesh.vertices = vertices;
            var normalMatrix = delta.inverse.transpose;
            var normals = mesh.normals;
            for (var i = 0; i < normals.Length; i++) normals[i] = normalMatrix.MultiplyVector(normals[i]).normalized;
            if (normals.Length != 0) mesh.normals = normals;
            var tangents = mesh.tangents;
            var sign = delta.determinant < 0 ? -1f : 1f;
            for (var i = 0; i < tangents.Length; i++)
            {
                var t = delta.MultiplyVector(tangents[i]).normalized;
                tangents[i] = new Vector4(t.x, t.y, t.z, tangents[i].w * sign);
            }
            if (tangents.Length != 0) mesh.tangents = tangents;
            if (sign < 0)
            {
                for (var sub = 0; sub < mesh.subMeshCount; sub++)
                {
                    if (mesh.GetTopology(sub) != MeshTopology.Triangles) continue;
                    var indices = mesh.GetIndices(sub);
                    for (var i = 0; i < indices.Length; i += 3)
                        (indices[i], indices[i + 1]) = (indices[i + 1], indices[i]);
                    mesh.SetIndices(indices, MeshTopology.Triangles, sub, false);
                }
            }
            mesh.RecalculateBounds();
            return mesh;
        }
        catch { UnityEngine.Object.DestroyImmediate(mesh); throw; }
    }

    internal static bool TryTRS(Matrix4x4 matrix, out Vector3 position, out Quaternion rotation, out Vector3 scale)
    {
        position = matrix.GetColumn(3);
        Vector3 x = matrix.GetColumn(0), y = matrix.GetColumn(1), z = matrix.GetColumn(2);
        scale = new Vector3(x.magnitude, y.magnitude, z.magnitude);
        rotation = Quaternion.identity;
        if (Mathf.Min(scale.x, scale.y, scale.z) < 0.00001f) return false;
        if (matrix.determinant < 0) scale.x = -scale.x;
        x /= scale.x; y /= scale.y; z /= scale.z;
        if (Mathf.Abs(Vector3.Dot(x, y)) > 0.0001f || Mathf.Abs(Vector3.Dot(x, z)) > 0.0001f ||
            Mathf.Abs(Vector3.Dot(y, z)) > 0.0001f) return false;
        rotation = Quaternion.LookRotation(z, y);
        return true;
    }

    internal static Vector3 SnapGrid(Vector3 point, Vector3 step)
    {
        for (var i = 0; i < 3; i++)
            if (Mathf.Abs(step[i]) > 0.00001f) point[i] = Mathf.Round(point[i] / step[i]) * step[i];
        return point;
    }
}
