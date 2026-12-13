using UnityEditor;
using UnityEngine;

namespace Kogetsu.Library.Editor;

internal sealed class ProjectWindowSettingsWindow : EditorWindow
{
    private Vector2 _scroll;
    private GUIStyle _titleStyle;

    [MenuItem("Tools/Kogetsu Library/Project Window/Settings...", false, 0)]
    private static void Open()
    {
        var window = GetWindow<ProjectWindowSettingsWindow>("Project Window Settings");
        window.minSize = new Vector2(420, 350);
        window.Show();
    }

    private void OnGUI()
    {
        using var scroll = new EditorGUILayout.ScrollViewScope(_scroll);
        _scroll = scroll.scrollPosition;
        using var padding = new EditorGUILayout.VerticalScope();
        GUILayout.Space(14);
        using (new EditorGUILayout.HorizontalScope())
        {
            GUILayout.Space(16);
            using (new EditorGUILayout.VerticalScope())
            {
                _titleStyle ??= new GUIStyle(EditorStyles.boldLabel) { fontSize = 16 };
                GUILayout.Label("Project Window", _titleStyle);
                GUILayout.Label("File names and Git status icons", EditorStyles.miniLabel);
                GUILayout.Space(16);
                DrawOptions();
            }
            GUILayout.Space(16);
        }
    }

    internal static void DrawOptions()
    {
        var git = ProjectWindowEnhancements.GitEnabled;
        var extensions = ProjectWindowEnhancements.ExtensionsEnabled;
        var mode = ProjectWindowEnhancements.DisplayMode;
        EditorGUI.BeginChangeCheck();
        extensions = EditorGUILayout.ToggleLeft("Show file extensions", extensions);
        GUILayout.Space(8);
        using (new EditorGUI.DisabledScope(!extensions))
        {
            GUILayout.Label("Extension style", EditorStyles.boldLabel);
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Toggle(mode == FileExtensionDisplayMode.DotExtension,
                        ".extension  (Default)", EditorStyles.miniButtonLeft, GUILayout.Height(30)))
                    mode = FileExtensionDisplayMode.DotExtension;
                if (GUILayout.Toggle(mode == FileExtensionDisplayMode.ColoredBadge,
                        "Colored badge", EditorStyles.miniButtonRight, GUILayout.Height(30)))
                    mode = FileExtensionDisplayMode.ColoredBadge;
            }
            GUILayout.Space(10);
            DrawPreview(mode);
        }
        GUILayout.Space(12);
        git = EditorGUILayout.ToggleLeft("Git status icons", git);
        if (EditorGUI.EndChangeCheck()) ProjectWindowEnhancements.SetOptions(git, extensions, mode);
        GUILayout.Space(10);
        using (new EditorGUILayout.HorizontalScope())
        {
            if (GUILayout.Button("Refresh Git Status")) ProjectWindowEnhancements.Refresh();
            if (GUILayout.Button("Use default style"))
                ProjectWindowEnhancements.SetOptions(git, extensions, FileExtensionDisplayMode.DotExtension);
        }
        GUILayout.Space(10);
        GUILayout.Label("Saved for this project. File name casing stays unchanged.", EditorStyles.wordWrappedMiniLabel);
        GUILayout.Label("Rename edits the name and keeps the original extension.", EditorStyles.wordWrappedMiniLabel);
        if (!UnityVersionControlIcons.Available)
            EditorGUILayout.HelpBox("Unity Version Control is required for the original Git status icons.", MessageType.Warning);
        if (!string.IsNullOrEmpty(ProjectWindowEnhancements.Snapshot.Error))
            EditorGUILayout.HelpBox(ProjectWindowEnhancements.Snapshot.Error, MessageType.Info);
        if (!string.IsNullOrEmpty(ProjectFileNames.Error))
            EditorGUILayout.HelpBox(ProjectFileNames.Error, MessageType.Warning);
    }

    private static void DrawPreview(FileExtensionDisplayMode mode)
    {
        var rect = GUILayoutUtility.GetRect(100, 64, GUILayout.ExpandWidth(true));
        EditorGUI.DrawRect(rect, EditorGUIUtility.isProSkin ? new Color(0.16f, 0.16f, 0.16f) : new Color(0.92f, 0.92f, 0.92f));
        GUI.Label(new Rect(rect.x + 12, rect.y + 6, rect.width - 24, 16), "Preview", EditorStyles.miniLabel);
        var icon = EditorGUIUtility.ObjectContent(null, typeof(MonoScript)).image;
        GUI.DrawTexture(new Rect(rect.x + 12, rect.y + 32, 16, 16), icon, ScaleMode.ScaleToFit);
        var textRect = new Rect(rect.x + 34, rect.y + 30, rect.width - 46, 20);
        if (mode == FileExtensionDisplayMode.DotExtension) GUI.Label(textRect, "PlayerController.cs", EditorStyles.label);
        else
        {
            GUI.Label(textRect, "PlayerController", EditorStyles.label);
            var width = EditorStyles.label.CalcSize(new GUIContent("PlayerController")).x;
            FileExtensionBadge.Draw(new Rect(textRect.x + width + FileExtensionBadge.Gap,
                textRect.y + 3, FileExtensionBadge.Width("cs"), FileExtensionBadge.Height), "cs", "PlayerController.cs");
        }
    }
}
