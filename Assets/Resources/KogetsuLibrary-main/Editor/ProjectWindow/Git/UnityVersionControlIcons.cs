using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace Kogetsu.Library.Editor;

internal static class UnityVersionControlIcons
{
    private static readonly Dictionary<GitAssetState, Texture> _icons = new();
    private static Type _images;
    private static Func<Rect, Rect> _getRect;
    private static bool _resolved;
    private static bool _dark;

    internal static bool Available { get { Resolve(); return _images != null; } }

    private static void Resolve()
    {
        if (_resolved) return;
        _resolved = true;
        _images = Type.GetType("Unity.PlasticSCM.Editor.UI.Images, Unity.PlasticSCM.Editor");
        var assembly = _images?.Assembly;
        var method = assembly?.GetType("Unity.PlasticSCM.Editor.UI.GetOverlayRect")?
            .GetMethod("ForSelectionRect", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
        if (method != null) _getRect = (Func<Rect, Rect>)Delegate.CreateDelegate(typeof(Func<Rect, Rect>), method);
    }

    internal static Texture Get(GitAssetState state)
    {
        Resolve();
        if (_images == null || state == GitAssetState.Clean) return null;
        if (_dark != EditorGUIUtility.isProSkin) { _icons.Clear(); _dark = EditorGUIUtility.isProSkin; }
        if (_icons.TryGetValue(state, out var icon) && icon != null) return icon;
        var name = state switch
        {
            GitAssetState.Ignored => "GetIgnoredOverlayIcon",
            GitAssetState.Untracked => "GetPrivateOverlayIcon",
            GitAssetState.Added => "GetAddedOverlayIcon",
            GitAssetState.Deleted => "GetDeletedLocalOverlayIcon",
            GitAssetState.Renamed => "GetMovedOverlayIcon",
            GitAssetState.Conflicted => "GetConflictedOverlayIcon",
            _ => "GetCheckedOutOverlayIcon"
        };
        icon = _images.GetMethod(name, BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public)?
            .Invoke(null, null) as Texture;
        _icons[state] = icon;
        return icon;
    }

    internal static Rect GetRect(Rect selection)
    {
        Resolve();
        if (_getRect != null) return _getRect(selection);
        // Same geometry as com.unity.collab-proxy 2.14, for package versions without this helper.
        if (Mathf.Approximately(selection.height, 16f))
            return new Rect(selection.x + 4f + (Mathf.Approximately(selection.x, 14f) ? 3f : 0f), selection.y + 4f, 16f, 16f);
        return new Rect(selection.x + 20f * selection.width / 32f - 1f,
            selection.y + 20f * selection.height / 32f - 13f, selection.width / 2f, selection.height / 2f);
    }
}
