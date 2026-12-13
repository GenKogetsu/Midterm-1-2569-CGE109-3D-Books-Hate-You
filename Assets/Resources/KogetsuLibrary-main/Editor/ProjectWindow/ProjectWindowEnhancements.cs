using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;

namespace Kogetsu.Library.Editor;

internal enum FileExtensionDisplayMode { DotExtension, ColoredBadge }

[InitializeOnLoad]
internal static class ProjectWindowEnhancements
{
    private const string MenuRoot = "Tools/Kogetsu Library/Project Window/";
    private static readonly string _projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
    private static readonly string _preferenceRoot = "Kogetsu.ProjectWindow." + _projectRoot;
    private static readonly Dictionary<string, string> _paths = new();
    private static readonly CancellationTokenSource _cancellation = new();
    private static Task<GitStatusSnapshot> _pending;
    private static GitStatusSnapshot _snapshot = new();
    private static double _nextGit;
    private static double _nextNames;
    private static bool _disposed;
    private static readonly GUIContent _tooltip = new();

    internal static bool GitEnabled => EditorPrefs.GetBool(_preferenceRoot + ".Git", true);
    internal static bool ExtensionsEnabled => EditorPrefs.GetBool(_preferenceRoot + ".Extensions", true);
    internal static FileExtensionDisplayMode DisplayMode => EditorPrefs.GetInt(_preferenceRoot + ".DisplayMode", 0) == 1
        ? FileExtensionDisplayMode.ColoredBadge : FileExtensionDisplayMode.DotExtension;
    internal static GitStatusSnapshot Snapshot => _snapshot;

    internal static void SetOptions(bool git, bool extensions, FileExtensionDisplayMode mode)
    {
        EditorPrefs.SetBool(_preferenceRoot + ".Git", git);
        EditorPrefs.SetBool(_preferenceRoot + ".Extensions", extensions);
        EditorPrefs.SetInt(_preferenceRoot + ".DisplayMode", (int)mode);
        ProjectFileNames.Apply(extensions);
        Refresh();
    }

    static ProjectWindowEnhancements()
    {
        EditorApplication.update += Update;
        EditorApplication.projectWindowItemOnGUI += Draw;
        EditorApplication.projectWindowItemByEntityIdOnGUI += ProjectFileNames.Draw;
        EditorApplication.projectChanged += Refresh;
        EditorApplication.focusChanged += OnFocusChanged;
        AssemblyReloadEvents.beforeAssemblyReload += Dispose;
        EditorApplication.quitting += Dispose;
    }

    internal static void Refresh()
    {
        _nextGit = 0;
        _nextNames = 0;
        _paths.Clear();
        ProjectFileNames.Restore();
        EditorApplication.RepaintProjectWindow();
    }

    private static void OnFocusChanged(bool focused) { if (focused) Refresh(); }

    private static void Update()
    {
        if (_disposed) return;
        var now = EditorApplication.timeSinceStartup;
        if (_pending != null && _pending.IsCompleted)
        {
            if (_pending.Status == TaskStatus.RanToCompletion) _snapshot = _pending.Result;
            _pending = null;
            EditorApplication.RepaintProjectWindow();
        }
        if (GitEnabled && _pending == null && now >= _nextGit)
        {
            _nextGit = now + 4;
            _pending = Task.Run(() => GitStatusReader.Read(_projectRoot, _cancellation.Token), _cancellation.Token);
        }
        if (now < _nextNames) return;
        _nextNames = now + 0.15;
        ProjectFileNames.Apply(ExtensionsEnabled);
    }

    private static void Draw(string guid, Rect selection)
    {
        if (Event.current.type != EventType.Repaint || !GitEnabled || string.IsNullOrEmpty(guid)) return;
        if (!_paths.TryGetValue(guid, out var path)) _paths[guid] = path = AssetDatabase.GUIDToAssetPath(guid);
        if (string.IsNullOrEmpty(path)) return;
        var state = _snapshot.GetState(path);
        var texture = UnityVersionControlIcons.Get(state);
        if (texture == null) return;
        var overlay = UnityVersionControlIcons.GetRect(selection);
        GUI.DrawTexture(overlay, texture, ScaleMode.ScaleToFit);
        var tooltipRect = overlay;
        if (selection.width <= selection.height)
            tooltipRect = new Rect(overlay.x - 3, overlay.y - 3, overlay.width + 6, overlay.height + 6);
        _tooltip.text = string.Empty;
        _tooltip.tooltip = _snapshot.Details.TryGetValue(path, out var detail) ? detail : "Git: " + state;
        GUI.Label(tooltipRect, _tooltip);
    }

    [MenuItem(MenuRoot + "Git Status Icons", false, 100)]
    private static void ToggleGit()
    {
        EditorPrefs.SetBool(_preferenceRoot + ".Git", !GitEnabled);
        Refresh();
    }

    [MenuItem(MenuRoot + "Git Status Icons", true)]
    private static bool ValidateGit() { Menu.SetChecked(MenuRoot + "Git Status Icons", GitEnabled); return true; }

    [MenuItem(MenuRoot + "Show File Extensions", false, 101)]
    private static void ToggleExtensions()
    {
        EditorPrefs.SetBool(_preferenceRoot + ".Extensions", !ExtensionsEnabled);
        ProjectFileNames.Apply(ExtensionsEnabled);
        Refresh();
    }

    [MenuItem(MenuRoot + "Show File Extensions", true)]
    private static bool ValidateExtensions() { Menu.SetChecked(MenuRoot + "Show File Extensions", ExtensionsEnabled); return true; }

    [MenuItem(MenuRoot + "Refresh Git Status", false, 120)]
    private static void RefreshMenu() => Refresh();

    private static void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _cancellation.Cancel();
        ProjectFileNames.Uninstall();
        EditorApplication.update -= Update;
        EditorApplication.projectWindowItemOnGUI -= Draw;
        EditorApplication.projectWindowItemByEntityIdOnGUI -= ProjectFileNames.Draw;
        EditorApplication.projectChanged -= Refresh;
        EditorApplication.focusChanged -= OnFocusChanged;
        AssemblyReloadEvents.beforeAssemblyReload -= Dispose;
        EditorApplication.quitting -= Dispose;
    }

    [SettingsProvider]
    private static SettingsProvider Preferences() => new("Preferences/Kogetsu Library/Project Window", SettingsScope.User)
    {
        guiHandler = _ => ProjectWindowSettingsWindow.DrawOptions(),
        keywords = new HashSet<string> { "Git", "extensions", "Project", "icons", "Kogetsu" }
    };
}
