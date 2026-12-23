using UnityEngine;
using UnityEngine.UI;

/// <summary>一层特效只提交一张图集。局部坐标原点在中心，角度用弧度，图集坐标从左上角起算。</summary>
public abstract class MotifGraphic : MaskableGraphic
{
    protected const float Tau = Mathf.PI * 2;
    protected static readonly Color Gold = new Color32(255, 203, 120, 255);
    protected static readonly Color Amber = new Color32(255, 147, 54, 255);
    protected static readonly Color Ice = new Color32(100, 225, 255, 255);
    protected static readonly Color Cream = new Color32(255, 245, 212, 255);

    // 图集左下角的白色像素供 UIStroke 使用。
    protected static readonly Rect Halo = Region(0, 0, 256, 256);
    protected static readonly Rect Star = Region(260, 1, 190, 190);
    protected static readonly Rect Wings = Region(262, 201, 210, 140);
    protected static readonly Rect Heart = Region(6, 269, 136, 136);
    protected static readonly Rect Petal = Region(180, 292, 52, 90);
    protected static readonly Rect Letter = Region(302, 400, 126, 84);
    private Texture2D sheet;
    public override Texture mainTexture => sheet != null ? sheet : Texture2D.whiteTexture;

    protected static T Create<T>(Transform parent, string atlas = "Visuals/LightMotifs") where T : MotifGraphic
    {
        var obj = new GameObject(typeof(T).Name, typeof(RectTransform), typeof(CanvasRenderer));
        var rect = (RectTransform)obj.transform;
        rect.SetParent(parent, false);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        var layer = obj.AddComponent<T>();
        layer.raycastTarget = false;
        layer.sheet = Resources.Load<Texture2D>(atlas);
        if (layer.sheet == null)
        {
            layer.enabled = false;
            Debug.LogWarning("未找到动效图集 " + atlas, obj);
        }
        return layer;
    }

    protected static Rect Region(float x, float y, float w, float h, float size = 512) =>
        new Rect(x / size, 1 - (y + h) / size, w / size, h / size);

    protected static Color Fade(Color tint, float opacity)
    {
        tint.a *= Mathf.Clamp01(opacity);
        return tint;
    }

    protected static Vector2 Unit(float radians) => new Vector2(Mathf.Cos(radians), Mathf.Sin(radians));

    protected static void Quad(VertexHelper mesh, Rect uv, Vector2 center, float width, float height,
        Color32 tint, float angle = 0)
    {
        if (tint.a == 0 || width <= 0 || height <= 0) return;
        var axis = Unit(angle);
        var dx = axis * (.5f * width);
        var dy = Vector2.Perpendicular(axis) * (.5f * height);
        int n = mesh.currentVertCount;
        mesh.AddVert(center - dx - dy, tint, uv.min);
        mesh.AddVert(center - dx + dy, tint, new Vector2(uv.xMin, uv.yMax));
        mesh.AddVert(center + dx + dy, tint, uv.max);
        mesh.AddVert(center + dx - dy, tint, new Vector2(uv.xMax, uv.yMin));
        mesh.AddTriangle(n, n + 1, n + 2);
        mesh.AddTriangle(n, n + 2, n + 3);
    }

    protected static void Glint(VertexHelper mesh, Vector2 p, float radius, Color tint, float strength, float angle = 0)
    {
        Quad(mesh, Halo, p, radius * 5, radius * 5, Fade(tint, .65f * strength));
        Quad(mesh, Star, p, radius * 2, radius * 2, Fade(Cream, strength), angle);
    }

    protected static void Arc(VertexHelper mesh, Vector2 center, Vector2 radius, float start,
        float sweep, float width, Color tint, bool trail = false)
    {
        int steps = Mathf.Max(1, Mathf.CeilToInt(Mathf.Abs(sweep) * 14));
        Vector2 a = center + Unit(start) * radius;
        for (int i = 1; i <= steps; i++)
        {
            float f = i / (float)steps;
            Vector2 b = center + Unit(start + sweep * f) * radius;
            mesh.Line(a, b, width, trail ? Fade(tint, (1 - f) * (1 - f)) : tint);
            a = b;
        }
    }

    // 不读写 UnityEngine.Random，避免视觉效果改变战斗随机序列。
    protected static float Noise(int index)
    {
        uint x = (uint)index * 747796405u + 2891336453u;
        x = ((x >> ((int)(x >> 28) + 4)) ^ x) * 277803737u;
        return ((x >> 22) ^ x) / (float)uint.MaxValue;
    }

    protected static float Ease(float t) => Mathf.SmoothStep(0, 1, t);

    protected static float Envelope(float age, float duration, float fadeIn, float fadeOut) =>
        Ease(age / fadeIn) * Ease((duration - age) / fadeOut);

    protected Vector2 CenterOf(RectTransform target) =>
        rectTransform.InverseTransformPoint(target.TransformPoint(target.rect.center));
}
