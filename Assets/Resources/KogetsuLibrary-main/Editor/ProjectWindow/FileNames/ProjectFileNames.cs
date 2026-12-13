using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace Kogetsu.Library.Editor;

internal static class ProjectFileNames
{
    private const BindingFlags Flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    private const BindingFlags StaticFlags = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
    private static readonly Type _browserType = typeof(UnityEditor.Editor).Assembly.GetType("UnityEditor.ProjectBrowser");
    private static readonly Dictionary<(Type, string), MemberInfo> _members = new();
    private static readonly Dictionary<object, (string Member, string Original, string Display)> _changed = new();
    private static readonly Dictionary<EntityId, FileLabel> _labels = new();
    private static readonly Dictionary<EntityId, object> _renames = new();
    private static readonly Dictionary<IMGUIContainer, (Action Original, Action Wrapper)> _hooks = new();
    private static readonly Dictionary<GUIStyle, int> _padding = new();
    private static GUIStyle _listStyle;
    private static GUIStyle _gridStyle;
    private static bool _insideRepaint;
    internal static string Error { get; private set; }

    private sealed class FileLabel
    {
        internal string Name;
        internal string Extension;
        internal string Path;
    }

    internal static void Apply(bool enabled)
    {
        if (!enabled) { Uninstall(); return; }
        if (_browserType == null) { Error = "This Unity version has no supported ProjectBrowser."; return; }
        var live = new HashSet<IMGUIContainer>();
        foreach (EditorWindow browser in Resources.FindObjectsOfTypeAll(_browserType))
        {
            var container = browser.rootVisualElement.parent?.Q<IMGUIContainer>();
            if (container == null) continue;
            live.Add(container);
            if (_hooks.ContainsKey(container) || container.onGUIHandler == null) continue;
            var original = container.onGUIHandler;
            Action wrapper = () =>
            {
                try
                {
                    PrepareRenames();
                    if (Event.current.type == EventType.Repaint)
                    {
                        PrepareLabels();
                        _insideRepaint = true;
                    }
                    original();
                }
                finally
                {
                    _insideRepaint = false;
                    RestoreLabels();
                    foreach (var pair in _padding) pair.Key.padding.right = pair.Value;
                    _padding.Clear();
                }
            };
            _hooks.Add(container, (original, wrapper));
            container.onGUIHandler = wrapper;
        }
        var stale = new List<IMGUIContainer>();
        foreach (var pair in _hooks) if (!live.Contains(pair.Key)) stale.Add(pair.Key);
        foreach (var container in stale)
        {
            if (container.onGUIHandler == _hooks[container].Wrapper) container.onGUIHandler = _hooks[container].Original;
            _hooks.Remove(container);
        }
    }

    private static void PrepareLabels()
    {
        _labels.Clear();
        try
        {
            foreach (var browser in Resources.FindObjectsOfTypeAll(_browserType))
            {
                var local = Get(Get(browser, "m_ListArea"), "m_LocalAssets");
                if (Get(Get(local, "m_FilteredHierarchy"), "results") is IEnumerable results)
                    foreach (var item in results)
                    {
                        if (Get(item, "isFolder") is true || Get(item, "isMainRepresentation") is false) continue;
                        SuppressLabel(item, "name", Get(item, "entityId"));
                    }
                var data = Get(Get(browser, "m_AssetTree"), "data");
                if (data?.GetType().GetMethod("GetRows", Flags)?.Invoke(data, null) is IEnumerable rows)
                    foreach (var item in rows) SuppressLabel(item, "displayName", Get(item, "id"));
            }
            Error = null;
        }
        catch (Exception exception)
        {
            Error = "File extension badges are unavailable: " + exception.GetBaseException().Message;
            Restore();
        }
    }

    private static void SuppressLabel(object item, string member, object identity)
    {
        if (!(identity is EntityId id) || !AssetDatabase.IsMainAsset(id)) return;
        var path = AssetDatabase.GetAssetPath(id);
        if (string.IsNullOrEmpty(path) || AssetDatabase.IsValidFolder(path)) return;
        var extension = Path.GetExtension(path).TrimStart('.');
        if (extension.Length == 0) return;
        var original = Get(item, member) as string;
        if (original == null) return;
        _labels[id] = new FileLabel { Name = original, Extension = extension, Path = path };
        // Input and Rename use the original stem; only Repaint replaces the caption with name + badge.
        var display = ProjectWindowEnhancements.DisplayMode == FileExtensionDisplayMode.ColoredBadge
            ? string.Empty : Path.GetFileName(path);
        _changed[item] = (member, original, display);
        Set(item, member, display);
    }

    private static void PrepareRenames()
    {
        _renames.Clear();
        foreach (var browser in Resources.FindObjectsOfTypeAll(_browserType))
        {
            var area = Get(browser, "m_ListArea");
            RegisterRename(area?.GetType().GetMethod("GetRenameOverlay", Flags)?.Invoke(area, null), area);
            RegisterRename(Get(Get(browser, "m_AssetTreeState"), "renameOverlay"), null);
        }
    }

    private static void RegisterRename(object overlay, object area)
    {
        if (overlay == null || !(overlay.GetType().GetMethod("IsRenaming", Flags)?.Invoke(overlay, null) is true)
            || Get(overlay, "isWaitingForDelay") is true || !(Get(overlay, "userData") is EntityId id)) return;
        var extension = Path.GetExtension(AssetDatabase.GetAssetPath(id)).TrimStart('.');
        if (extension.Length == 0 || !AssetDatabase.IsMainAsset(id)) return;
        _renames[id] = overlay;
        var reserve = (int)(ProjectWindowEnhancements.DisplayMode == FileExtensionDisplayMode.ColoredBadge
            ? FileExtensionBadge.Width(extension) : EditorStyles.label.CalcSize(new GUIContent("." + extension)).x)
            + (int)FileExtensionBadge.Gap + 4;
        AddPadding(GUI.skin.FindStyle("PR TextField"), reserve);
        for (var type = overlay.GetType(); type != null; type = type.BaseType)
            AddPadding(type.GetField("s_DefaultTextFieldStyle", StaticFlags)?.GetValue(null) as GUIStyle, reserve);
        var styles = area?.GetType().GetNestedType("Styles", BindingFlags.Public | BindingFlags.NonPublic);
        AddPadding(styles?.GetField("miniRenameField", StaticFlags)?.GetValue(null) as GUIStyle, reserve);
    }

    private static void AddPadding(GUIStyle style, int reserve)
    {
        if (style == null || _padding.ContainsKey(style)) return;
        _padding[style] = style.padding.right;
        style.padding.right += reserve;
    }

    internal static void Draw(EntityId id, Rect selection)
    {
        if (!_insideRepaint || !_labels.TryGetValue(id, out var file)) return;
        _listStyle ??= CaptionStyle("OL ResultLabel");
        _gridStyle ??= CaptionStyle("ProjectBrowserGridLabel");
        var grid = selection.height > 20f;
        var style = grid ? _gridStyle : _listStyle;
        var caption = grid
            ? new Rect(selection.x + 1, selection.yMax - 16, selection.width - 2, 16)
            : new Rect(selection.x + 18, selection.y, selection.width - 22, selection.height);
        if (caption.width < 20) return;
        var rename = _renames.TryGetValue(id, out var overlay);
        var badges = ProjectWindowEnhancements.DisplayMode == FileExtensionDisplayMode.ColoredBadge;
        if (!badges && !rename) return;
        var name = rename ? Get(overlay, "name") as string ?? file.Name : file.Name;
        style.clipping = TextClipping.Clip;
        var suffixWidth = style.CalcSize(new GUIContent("." + file.Extension)).x + 2;
        var badgeWidth = Mathf.Min(badges ? FileExtensionBadge.Width(file.Extension) : suffixWidth, Mathf.Max(23, caption.width - 20));
        // Unity 6.6 CalcSize returns the ellipsis width when the style uses Ellipsis clipping.
        style.clipping = TextClipping.Clip;
        var textWidth = style.CalcSize(new GUIContent(name)).x;
        style.clipping = TextClipping.Ellipsis;
        var availableNameWidth = Mathf.Max(0, caption.width - badgeWidth - FileExtensionBadge.Gap);
        var nameWidth = Mathf.Min(Mathf.Ceil(textWidth) + 2, availableNameWidth);
        var left = grid && !rename ? caption.center.x - (nameWidth + FileExtensionBadge.Gap + badgeWidth) / 2 : caption.x;
        if (!rename)
        {
            var selected = Selection.Contains(id);
            style.clipping = textWidth + 2 <= availableNameWidth ? TextClipping.Clip : TextClipping.Ellipsis;
            style.Draw(new Rect(left, caption.y, nameWidth, caption.height), new GUIContent(name, file.Path),
                false, false, selected, EditorWindow.focusedWindow?.GetType() == _browserType);
        }
        var badge = new Rect(left + nameWidth + FileExtensionBadge.Gap,
            caption.y + (caption.height - FileExtensionBadge.Height) / 2, badgeWidth, FileExtensionBadge.Height);
        if (badges) FileExtensionBadge.Draw(badge, file.Extension, file.Path);
        else GUI.Label(new Rect(badge.x, caption.y, badge.width, caption.height), "." + file.Extension, style);
    }

    private static GUIStyle CaptionStyle(string name) => new(name)
    {
        alignment = TextAnchor.MiddleLeft, padding = new RectOffset(), margin = new RectOffset(),
        clipping = TextClipping.Ellipsis, wordWrap = false,
        fontSize = name == "ProjectBrowserGridLabel" ? 10 : 12,
        font = EditorStyles.label.font
    };

    internal static void Restore()
    {
        RestoreLabels();
        _labels.Clear();
    }

    private static void RestoreLabels()
    {
        foreach (var pair in _changed)
            if (Equals(Get(pair.Key, pair.Value.Member), pair.Value.Display)) Set(pair.Key, pair.Value.Member, pair.Value.Original);
        _changed.Clear();
    }

    internal static void Uninstall()
    {
        foreach (var pair in _hooks)
            if (pair.Key.onGUIHandler == pair.Value.Wrapper) pair.Key.onGUIHandler = pair.Value.Original;
        _hooks.Clear();
        Restore();
    }

    private static MemberInfo Find(Type type, string name)
    {
        var key = (type, name);
        if (_members.TryGetValue(key, out var member)) return member;
        for (var current = type; current != null; current = current.BaseType)
        {
            member = (MemberInfo)current.GetField(name, Flags) ?? current.GetProperty(name, Flags);
            if (member != null) break;
        }
        _members[key] = member;
        return member;
    }

    private static object Get(object target, string name) => target == null ? null : Find(target.GetType(), name) switch
    {
        FieldInfo field => field.GetValue(target), PropertyInfo property => property.GetValue(target), _ => null
    };

    private static void Set(object target, string name, string value)
    {
        switch (Find(target.GetType(), name))
        {
            case FieldInfo field: field.SetValue(target, value); break;
            case PropertyInfo property when property.CanWrite: property.SetValue(target, value); break;
        }
    }
}
