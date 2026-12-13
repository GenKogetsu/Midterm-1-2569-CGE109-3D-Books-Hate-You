using System.Collections.Generic;
using UnityEditor;
using UnityEditor.ShortcutManagement;
using UnityEngine;

namespace Kogetsu.Library.Editor;

[InitializeOnLoad]
internal static class MayaTransformTools
{
    private const string Menu = "Tools/Kogetsu Library/3D Transform/";
    private const string EnabledKey = "Kogetsu.TransformTools.Enabled";
    private static Transform _target;
    private static SceneView _view;
    private static Vector3 _pivot;
    private static bool _active;
    private static bool _vertex;
    private static bool _grid;
    private static bool _oldHidden;
    private static int _hotControl;
    private static Vector3? _vertexPoint;
    private static readonly Dictionary<Mesh, Vector3[]> _vertices = new();

    static MayaTransformTools()
    {
        SceneView.beforeSceneGui += BeforeSceneGUI;
        SceneView.duringSceneGui += DuringSceneGUI;
        Selection.selectionChanged += OnSelectionChanged;
        AssemblyReloadEvents.beforeAssemblyReload += Cancel;
        EditorApplication.playModeStateChanged += _ => Cancel();
        EditorApplication.update += CheckFocus;
    }

    [MenuItem(Menu + "Enable D Hold Pivot Editing", false, 0)]
    private static void ToggleEnabled()
    {
        EditorPrefs.SetBool(EnabledKey, !EditorPrefs.GetBool(EnabledKey, true));
        Cancel();
    }

    [MenuItem(Menu + "Enable D Hold Pivot Editing", true)]
    private static bool ValidateEnabled()
    {
        UnityEditor.Menu.SetChecked(Menu + "Enable D Hold Pivot Editing", EditorPrefs.GetBool(EnabledKey, true));
        return true;
    }

    [Shortcut("Kogetsu Library/3D Transform/Freeze Transform", typeof(SceneView), KeyCode.F,
        ShortcutModifiers.Action | ShortcutModifiers.Alt)]
    private static void FreezeShortcut(ShortcutArguments args) => FreezeSelection();

    [MenuItem(Menu + "Freeze Transform", false, 20)]
    private static void FreezeSelection()
    {
        Cancel();
        if (Selection.transforms.Length != 1)
        {
            Notify("Select exactly one object or hierarchy root.");
            return;
        }
        if (!TransformOperations.Freeze(Selection.activeTransform, out var error)) Notify(error);
        else Notify("Frozen: Position 0, Rotation 0, Scale 1 (local).");
        SceneView.RepaintAll();
    }

    [MenuItem(Menu + "Shortcuts and Help", false, 40)]
    private static void Help() => EditorUtility.DisplayDialog("Kogetsu 3D Transform",
        "Select one scene object, focus Scene View, then hold D and drag the pivot handle.\n\n" +
        "D + V: hold V, point at a mesh vertex, then click or drag to snap.\n" +
        "D + X or D + Ctrl/Cmd: snap to world grid using Unity's Move snap increments.\n" +
        "Ctrl/Cmd + Alt + F: Freeze local Position/Rotation/Scale. Rebind in Edit > Shortcuts > Kogetsu Library.\n" +
        "Mouse release: apply. Escape: cancel the current preview. Ctrl/Cmd + Z: Undo.\n\n" +
        "Works with static meshes and hierarchy roots. Rigged/animated objects and operations that would distort children or primitive colliders are protected.\n" +
        "Mesh copies are saved to Assets/KogetsuGenerated/TransformTools; source meshes are never edited.", "OK");

    private static void BeforeSceneGUI(SceneView view)
    {
        var e = Event.current;
        if (!EditorPrefs.GetBool(EnabledKey, true)) return;
        if (e.type == EventType.KeyDown && e.keyCode == KeyCode.D && !_active &&
            e.modifiers == EventModifiers.None && !EditorGUIUtility.editingTextField &&
            !EditorApplication.isPlayingOrWillChangePlaymode && GUIUtility.hotControl == 0 &&
            EditorWindow.focusedWindow == view)
        {
            if (Selection.transforms.Length != 1)
            {
                view.ShowNotification(new GUIContent("Select exactly one object or hierarchy root."));
                e.Use();
                return;
            }
            if (!TransformOperations.CanEdit(Selection.activeTransform, out var error))
            {
                view.ShowNotification(new GUIContent(error));
                e.Use();
                return;
            }
            Begin(view, Selection.activeTransform);
            e.Use();
        }
        if (!_active || _view != view) return;
        if (e.type == EventType.KeyDown && e.keyCode == KeyCode.D)
        {
            e.Use();
        }
        else if (e.type == EventType.KeyUp && e.keyCode == KeyCode.D)
        {
            Commit();
            Cancel();
            e.Use();
        }
        else if (e.type == EventType.KeyDown && e.keyCode == KeyCode.Escape)
        {
            Cancel();
            e.Use();
        }
        else if ((e.type == EventType.KeyDown || e.type == EventType.KeyUp) &&
                 (e.keyCode == KeyCode.V || e.keyCode == KeyCode.X))
        {
            var down = e.type == EventType.KeyDown;
            if (e.keyCode == KeyCode.V) _vertex = down;
            else _grid = down;
            _vertexPoint = null;
            e.Use();
            view.Repaint();
        }
    }

    private static void Begin(SceneView view, Transform target)
    {
        _target = target;
        _view = view;
        _pivot = target.position;
        _oldHidden = Tools.hidden;
        Tools.hidden = true;
        _active = true;
        _vertex = _grid = false;
        _vertices.Clear();
        view.Repaint();
    }

    private static void DuringSceneGUI(SceneView view)
    {
        if (!_active || _view != view || !_target) return;
        var e = Event.current;
        var mouseUp = e.rawType == EventType.MouseUp && e.button == 0;
        if (e.type == EventType.Layout) HandleUtility.AddDefaultControl(GUIUtility.GetControlID(FocusType.Passive));
        if (_vertex && !e.alt)
        {
            if (e.type == EventType.MouseMove || e.type == EventType.MouseDrag || e.type == EventType.MouseDown)
            {
                _vertexPoint = FindVertex(e.mousePosition);
                view.Repaint();
            }
            if ((e.type == EventType.MouseDown || e.type == EventType.MouseDrag) && e.button == 0)
            {
                if (_vertexPoint.HasValue) _pivot = _vertexPoint.Value;
                e.Use();
            }
            using (new Handles.DrawingScope(new Color(1f, 0.78f, 0.18f)))
            {
                if (_vertexPoint.HasValue && e.type == EventType.Repaint)
                    Handles.DotHandleCap(0, _vertexPoint.Value, Quaternion.identity,
                        HandleUtility.GetHandleSize(_vertexPoint.Value) * 0.07f, EventType.Repaint);
                Handles.DrawLine(_target.position, _pivot);
            }
        }
        else
        {
            EditorGUI.BeginChangeCheck();
            var next = Handles.PositionHandle(_pivot,
                Tools.pivotRotation == PivotRotation.Local ? _target.rotation : Quaternion.identity);
            if (EditorGUI.EndChangeCheck())
            {
                _pivot = _grid || e.control || e.command
                    ? TransformMeshUtility.SnapGrid(next, EditorSnapSettings.move) : next;
                _hotControl = GUIUtility.hotControl;
            }
        }
        if (mouseUp)
        {
            Commit();
            _hotControl = 0;
        }
        Handles.Label(_pivot, "  PIVOT");
        DrawHints(view, _vertex ? "VERTEX" : _grid || e.control || e.command ? "GRID" : "FREE");
    }

    private static Vector3? FindVertex(Vector2 mouse)
    {
        // Native vertex picking also finds silhouette corners where a surface ray misses.
        if (HandleUtility.FindNearestVertex(mouse, out Vector3 nativePoint, out GameObject nativeObject) &&
            nativeObject && !SceneVisibilityManager.instance.IsHidden(nativeObject))
        {
            var screen = HandleUtility.WorldToGUIPointWithDepth(nativePoint);
            if (screen.z > 0 && ((Vector2)screen - mouse).sqrMagnitude <= 32f * 32f) return nativePoint;
        }
        var picked = HandleUtility.PickGameObject(mouse, false);
        if (!picked) return null;
        var bestDistance = 32f * 32f;
        Vector3? best = null;
        foreach (var filter in picked.GetComponentsInChildren<MeshFilter>())
        {
            var renderer = filter.GetComponent<MeshRenderer>();
            if (!renderer || !renderer.enabled || !filter.sharedMesh || SceneVisibilityManager.instance.IsHidden(filter.gameObject)) continue;
            if (!_vertices.TryGetValue(filter.sharedMesh, out var vertices))
            {
                vertices = TransformMeshUtility.ReadVertices(filter.sharedMesh);
                _vertices.Add(filter.sharedMesh, vertices);
            }
            foreach (var vertex in vertices)
            {
                var world = filter.transform.TransformPoint(vertex);
                var screen = HandleUtility.WorldToGUIPointWithDepth(world);
                if (screen.z <= 0) continue;
                var distance = ((Vector2)screen - mouse).sqrMagnitude;
                if (distance >= bestDistance) continue;
                bestDistance = distance;
                best = world;
            }
        }
        return best;
    }

    private static void DrawHints(SceneView view, string mode)
    {
        Handles.BeginGUI();
        var width = Mathf.Min(510, view.position.width - 80);
        GUILayout.BeginArea(new Rect(56, 76, width, 90), EditorStyles.helpBox);
        GUILayout.Label("KOGETSU  /  PIVOT EDIT  /  " + mode, EditorStyles.boldLabel);
        GUILayout.Label("Hold D + drag   |   V: vertex   |   X / Ctrl: grid", EditorStyles.miniLabel);
        GUILayout.Label("Release mouse: apply   |   Esc: cancel   |   Ctrl+Alt+F: freeze", EditorStyles.miniLabel);
        GUILayout.Label("Model stays in place. Original mesh is preserved.", EditorStyles.miniLabel);
        GUILayout.EndArea();
        Handles.EndGUI();
    }

    private static void Commit()
    {
        if (!_target || (_pivot - _target.position).sqrMagnitude < 0.0000000001f) return;
        // Asset imports can dispatch selection/focus callbacks while the operation is running.
        var target = _target;
        if (!TransformOperations.MovePivot(target, _pivot, out var error)) Notify(error);
        else Tools.pivotMode = PivotMode.Pivot;
        if (target) _pivot = target.position;
        _vertices.Clear();
        SceneView.RepaintAll();
    }

    private static void OnSelectionChanged()
    {
        if (_active && (Selection.transforms.Length != 1 || Selection.activeTransform != _target)) Cancel();
    }

    private static void Cancel()
    {
        if (!_active) return;
        if (_hotControl != 0 && GUIUtility.hotControl == _hotControl) GUIUtility.hotControl = 0;
        Tools.hidden = _oldHidden;
        _active = _vertex = _grid = false;
        _target = null;
        _view = null;
        _vertexPoint = null;
        _hotControl = 0;
        _vertices.Clear();
        SceneView.RepaintAll();
    }

    private static void CheckFocus()
    {
        if (_active && (!_target || EditorWindow.focusedWindow != _view ||
            !UnityEditorInternal.InternalEditorUtility.isApplicationActive)) Cancel();
    }

    private static void Notify(string message)
    {
        var view = SceneView.lastActiveSceneView;
        if (view) view.ShowNotification(new GUIContent(message), 5);
    }
}
