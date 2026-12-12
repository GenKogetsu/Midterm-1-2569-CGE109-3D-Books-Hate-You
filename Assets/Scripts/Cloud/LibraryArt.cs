#region Imports
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#endregion

// Drawn on a 40-unit grid so the book marks stay sharp at any canvas scale.
[RequireComponent(typeof(CanvasRenderer))]
public sealed class LibraryArt : MaskableGraphic
{
    [SerializeField] private string _symbol;
    private VertexHelper _mesh;
    private static Sprite _corner;

    public static Sprite Rounded
    {
        get
        {
            if (_corner) return _corner;
            const int side = 64;
            var texture = new Texture2D(side, side, TextureFormat.RGBA32, false)
                { name = "Page corners", wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < side; y++)
            for (int x = 0; x < side; x++)
            {
                var d = new Vector2(x - 31.5f, y - 31.5f);
                texture.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(31.5f - d.magnitude)));
            }
            texture.Apply(false, true);
            _corner = Sprite.Create(texture, new Rect(0, 0, side, side), Vector2.one * 0.5f, 100,
                0, SpriteMeshType.FullRect, Vector4.one * 31);
            return _corner;
        }
    }

    public void Draw(string symbol, Color tint)
    {
        raycastTarget = false;
        _symbol = symbol;
        color = tint;
        SetVerticesDirty();
    }

    private void Triangle(Vector2 a, Vector2 b, Vector2 c)
    {
        int i = _mesh.currentVertCount;
        _mesh.AddVert(a, color, Vector2.zero);
        _mesh.AddVert(b, color, Vector2.zero);
        _mesh.AddVert(c, color, Vector2.zero);
        _mesh.AddTriangle(i, i + 1, i + 2);
    }

    private void Line(float x1, float y1, float x2, float y2, float w = 4)
    {
        Vector2 a = new(x1, y1), b = new(x2, y2);
        Vector2 n = Vector2.Perpendicular(b - a).normalized * (w / 2);
        Triangle(a - n, a + n, b + n);
        Triangle(a - n, b + n, b - n);
    }

    private void Stroke(params float[] points)
    {
        for (int i = 2; i < points.Length; i += 2)
            Line(points[i-2], points[i-1], points[i], points[i+1]);
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        _mesh = vh;
        if (string.IsNullOrEmpty(_symbol)) return;
        string s = _symbol;
        if (s == "DISC")
        {
            const int sides = 180;
            for (int i = 0; i < sides; i++)
            {
                float a = 2 * Mathf.PI * i / sides;
                float b = 2 * Mathf.PI * (i + 1) / sides;
                Triangle(Vector2.zero, new Vector2(Mathf.Cos(b), Mathf.Sin(b)) * 390,
                    new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 390);
            }
        }
        else if (s == "STAMP")
        {
            for (int i = 0; i < 96; i++)
            {
                float a = i * Mathf.PI / 48;
                float b = a + Mathf.PI / 84;
                Line(352 * Mathf.Cos(a), 352 * Mathf.Sin(a), 352 * Mathf.Cos(b), 352 * Mathf.Sin(b), 4);
            }
        }
        else if (s == "RIBBON")
        {
            Line(0, 0, 0, 56, 56);
            Triangle(new(-28, 1), new(0, 1), new(-28, -19));
            Triangle(new(28, 1), new(0, 1), new(28, -19));
        }
        else if (s == "STAR")
        {
            for (int i = 0; i < 4; i++)
            {
                var rot = Quaternion.Euler(0, 0, 90 * i);
                Triangle(Vector2.zero, rot * new Vector3(0, 16), rot * new Vector3(5, 5));
                Triangle(Vector2.zero, rot * new Vector3(0, 16), rot * new Vector3(-5, 5));
                Triangle(Vector2.zero, rot * new Vector3(5, 5), rot * new Vector3(16, 0));
                Triangle(Vector2.zero, rot * new Vector3(-5, 5), rot * new Vector3(-16, 0));
            }
        }
        else if (s == "SAVE" || s.StartsWith("SAVE "))
        {
            Stroke(-13,-15, -13,13, 7,13, 13,7, 13,-13, -13,-13);
            Stroke(-6,13,-6,4,5,4,5,13);
            Stroke(-6,-13,-6,-4,6,-4,6,-13);
        }
        else if (s.Contains("LOAD") || s == "RETRY")
        {
            Stroke(-14,1,-14,-12,14,-12,14,1);
            Line(0,15,0,-4);
            Stroke(-9,5,0,-4,9,5);
        }
        else if (s.Contains("LEADER") || s.Contains("DEATHS"))
        {
            Line(-11,-13,-11,4,7); Line(0,-13,0,15,7); Line(11,-13,11,0,7);
        }
        else if (s == "MAIN MENU")
        {
            Stroke(-17,0,0,15,17,0);
            Stroke(-12,3,-12,-12,12,-12,12,3);
            Line(0,-13,0,-3,7);
        }
        else if (s.Contains("EXIT") || s == "LOG OUT")
        {
            Stroke(3,8,3,14,-13,14,-13,-14,3,-14,3,-8);
            Line(-5,0,15,0);
            Stroke(8,8,16,0,8,-8);
        }
        else if (s.Contains("NEW") || s.Contains("START OVER"))
        {
            Line(0,-14,0,14,6); Line(-14,0,14,0,6);
        }
        else if (s.StartsWith("SIGN"))
        {
            Stroke(-15,-12,-15,12,-4,10,0,6,4,10,15,12,15,-12,4,-10,0,-13,-4,-10,-15,-12);
            Line(0,7,0,-12);
        }
        else if (s == "PAUSE") { Line(-6,13,-6,-13,7); Line(6,13,6,-13,7); }
        else if (s == "CANCEL") { Line(-11,-11,11,11); Line(-11,11,11,-11); }
        else if (s == "BACK" || s == "PREVIOUS") Stroke(5,13,-8,0,5,-13);
        else if (s == "RESTART")
        {
            Stroke(-12,2,-7,11,5,12,13,5,12,-6,5,-13,-6,-11,-9,-8);
            Stroke(-15,12,-12,2,-2,5);
        }
        else Triangle(new(-10,14),new(14,0),new(-10,-14));
        _mesh = null;
    }
}
