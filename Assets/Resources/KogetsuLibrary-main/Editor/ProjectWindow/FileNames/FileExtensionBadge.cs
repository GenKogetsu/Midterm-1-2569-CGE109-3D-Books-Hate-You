using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Kogetsu.Library.Editor;

internal static class FileExtensionBadge
{
    internal const float Height = 14f;
    internal const float Gap = 6f;
    private static readonly Dictionary<string, Color> _colors = new(StringComparer.OrdinalIgnoreCase);
    private static readonly Color _fallback = Hex("60646C");
    private static GUIStyle _style;
    private static readonly GUIContent _content = new();

    static FileExtensionBadge()
    {
        Add("326B45", "cs");
        Add("365D94", "unity");
        Add("286D91", "prefab");
        Add("71518D", "asset");
        Add("806020", "mat");
        Add("24766D", "png");
        Add("5C702C", "jpg jpeg");
        Add("95522D", "fbx");
        Add("994866", "anim");
        Add("894575", "controller");
        Add("924343", "shader");
        Add("A04C32", "shadergraph");
        Add("814C91", "wav");
        Add("655398", "mp3 ogg");
        Add("86572D", "json");
        Add("426653", "asmdef asmref");
        Add("2D7080", "inputactions");
        Add("80516F", "overridecontroller");
        Add("895B69", "mask");
        Add("575B92", "mixer");
        Add("75519B", "playable");
        Add("945C2C", "uxml");
        Add("476F98", "uss tss");
        Add("885B74", "ttf otf");
        Add("315F88", "psd psb");
        Add("36715B", "tga tif tiff");
        Add("80662D", "hdr exr");
        Add("3D7374", "rendertexture");
        Add("39794E", "spriteatlas");
        Add("8C4660", "mp4 mov webm");
        Add("80504A", "hlsl cginc compute");
        Add("8B5946", "shadersubgraph");
        Add("826448", "obj dae");
        Add("A15E2D", "blend");
        Add("337B86", "ma mb");
        Add("4C6684", "max");
        Add("78652D", "lighting");
        Add("5D7045", "terrainlayer");
        Add("6D617E", "preset");
        Add("4B587C", "dll");
        Add("566875", "wlt");
        Add("4E6F89", "txt");
        Add("506590", "md");
        Add("3A7655", "csv");
        Add("9A5B35", "xml");
        Add("89546B", "yaml yml");
        Add("5D6090", "bytes");
        Add("76652F", "rsp");
    }

    internal static Color ColorFor(string extension)
    {
        if (_colors.TryGetValue(extension.TrimStart('.'), out var color)) return color;
        else return _fallback;
    }

    private static void Add(string color, string extensions)
    {
        foreach (var extension in extensions.Split(' ')) _colors.Add(extension, Hex(color));
    }

    private static Color Hex(string hex)
    {
        ColorUtility.TryParseHtmlString("#" + hex, out var color);
        return color;
    }

    private static GUIStyle Style => _style ??= new GUIStyle(EditorStyles.miniBoldLabel)
    {
        alignment = TextAnchor.MiddleCenter, fontSize = 9, fontStyle = FontStyle.Bold,
        padding = new RectOffset(5, 5, 0, 0), margin = new RectOffset(),
        clipping = TextClipping.Ellipsis, wordWrap = false,
        normal = { textColor = Color.white, background = null }
    };

    internal static float Width(string extension)
    {
        _content.text = extension;
        Style.clipping = TextClipping.Clip;
        var width = Style.CalcSize(_content).x;
        Style.clipping = TextClipping.Ellipsis;
        return Mathf.Max(23f, Mathf.Ceil(width));
    }

    internal static void Draw(Rect rect, string extension, string path)
    {
        if (Event.current.type != EventType.Repaint) return;
        var previous = GUI.color;
        GUI.color = Color.white;
        var color = ColorFor(extension);
        EditorGUI.DrawRect(rect, Color.Lerp(color, Color.white, 0.18f));
        EditorGUI.DrawRect(new Rect(rect.x + 1, rect.y + 1, rect.width - 2, rect.height - 2), color);
        _content.text = extension;
        _content.tooltip = path;
        Style.Draw(rect, _content, false, false, false, false);
        GUI.Label(rect, new GUIContent(string.Empty, path), GUIStyle.none);
        GUI.color = previous;
    }
}
