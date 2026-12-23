using UnityEngine;
using UnityEngine.UI;

/// <summary>开场表盘。使用项目的 UIStroke 绘制刻度和扫动的光点，不依赖联网或资源包。</summary>
public sealed class OpeningDial : MaskableGraphic
{
    private static readonly Color32 Amber = new Color32(255, 161, 73, 255);
    private static readonly Color32 Brass = new Color32(211, 154, 93, 190);
    private static readonly Color32 Ivory = new Color32(255, 231, 179, 255);
    private float phase;
    public float Revolution => phase;

    private void Update()
    {
        phase = (phase + Mathf.Min(Time.unscaledDeltaTime, .05f) * .48f) % 1;
        SetVerticesDirty();
    }

    private static Vector2 Direction(float turn)
    {
        float angle = turn * Mathf.PI * 2;
        return new Vector2(Mathf.Sin(angle), Mathf.Cos(angle));
    }

    private static void Arc(VertexHelper mesh, float radius, float thickness, float start, float length, Color32 ink)
    {
        int segments = Mathf.CeilToInt(length * 180);
        for (int i = 0; i <= segments; i++)
        {
            int n = mesh.currentVertCount;
            var dir = Direction(start + i * length / segments);
            mesh.AddVert(dir * radius, ink, Vector2.zero);
            mesh.AddVert(dir * (radius + thickness), ink, Vector2.zero);
            if (i == 0) continue;
            mesh.AddTriangle(n - 2, n, n + 1);
            mesh.AddTriangle(n - 2, n + 1, n - 1);
        }
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        // 外圈像秒针一样扫过刻度，内圈反向转动。亮点持续运动，慢设备也能看出仍在载入。
        mesh.Circle(Vector2.zero, 401, 0, new Color32(6, 12, 14, 172), default);
        Arc(mesh, 411, 2, 0, 1, Brass);
        Arc(mesh, 393, 2, 0, 1, new Color32(255, 212, 148, 105));
        Arc(mesh, 347, 2, 0, 1, Brass);
        for (int i = 0; i < 120; i++)
        {
            float at = i / 120f;
            var dir = Direction(at);
            bool major = i % 10 == 0;
            float fade = Mathf.Repeat(phase - at, 1f);
            Color32 mark = major ? Ivory : new Color32(205, 165, 113, 140);
            float light = Mathf.Clamp01(1 - fade * 6);
            mesh.Line(dir * (major ? 354 : i % 5 == 0 ? 365 : 374), dir * 385,
                major ? 5 : 2.5f, Color32.Lerp(mark, Amber, light));
        }
        for (int i = 0; i < 4; i++)
        {
            float at = i * .25f;
            var dir = Direction(at);
            Arc(mesh, 420, 4, at - .055f, .11f, Brass);
            Arc(mesh, 326, 2, at - phase * .5f, .17f, new Color32(255, 189, 115, 126));
            mesh.Line(dir * 402, dir * 440, 2, Brass);
            mesh.Circle(dir * 441, 5, 2, new Color32(29, 33, 30, 255), Ivory);
        }
        Arc(mesh, 408, 5, phase - .1f, .10f, Amber);
        Vector2 head = Direction(phase) * 411;
        mesh.Circle(head, 24, 0, new Color32(255, 112, 31, 40), default);
        mesh.Circle(head, 14, 0, new Color32(255, 141, 54, 100), default);
        mesh.Circle(head, 7, 0, Ivory, default);

        // 日期两侧的短横和时钟下方的跳动波形。
        for (int side = -1; side <= 1; side += 2)
        {
            mesh.Line(new Vector2(side * 142, 150), new Vector2(side * 211, 150), 2, Brass);
            mesh.Line(new Vector2(side * 119, -154), new Vector2(side * 211, -154), 2, Brass);
        }
        for (int i = -10; i <= 10; i++)
        {
            float strength = .5f + .5f * Mathf.Cos(i * .88f - phase * Mathf.PI * 6);
            float h = 3 + (1 - Mathf.Abs(i) / 11f) * (10 + 28 * strength);
            Vector2 c = new Vector2(i * 10, -154);
            mesh.Line(c - Vector2.up * h, c + Vector2.up * h, 4, Color32.Lerp(Brass, Ivory, strength));
        }
    }
}
