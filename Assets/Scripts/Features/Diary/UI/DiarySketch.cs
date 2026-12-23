using System;
using System.Globalization;
using UnityEngine;
using UnityEngine.UI;

/// <summary>在日记末页的空余纸面画一张便笺或怀表。作为正文的子节点跟随翻页、淡入和裁剪。</summary>
public sealed class DiarySketch : MotifGraphic
{
    private static readonly Rect Note = Region(0, 0, 900, 480, 1024);
    private static readonly Rect Watch = Region(0, 492, 792, 528, 1024);
    private static readonly Color Rust = new Color32(168, 77, 34, 226);
    private static readonly Color Ink = new Color32(43, 69, 75, 242);
    private float age, scale;
    private bool timepiece;
    private DateTime written;
    private string entry, text;

    public static DiarySketch Install(Text body) => Create<DiarySketch>(body.transform, "Visuals/JournalSketches");

    public void Show(Text body, string timestamp)
    {
        if (timestamp != entry || text != body.text) age = 0;
        text = body.text;
        entry = timestamp;
        bool valid = DateTime.TryParse(timestamp, CultureInfo.InvariantCulture, DateTimeStyles.None, out written);
        timepiece = valid && (text.Contains("时钟") || text.Contains("闹钟") || text.Contains("怀表") ||
            (!text.Contains("咖啡") && !text.Contains("太阳") && written.Day % 2 != 0));
        var rect = body.rectTransform.rect;
        float available = rect.height - Mathf.Ceil(body.preferredHeight) - 52;
        scale = Mathf.Min(1, Mathf.Min(rect.width / 900, available / (timepiece ? 600 : 480)));
        enabled = valid && scale >= .51f && !string.IsNullOrWhiteSpace(text);
        if (enabled) SetVerticesDirty();
    }

    private void Update()
    {
        if (age >= 2.4f) return;
        age += Mathf.Min(.065f, Time.unscaledDeltaTime);
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        Rect rect = rectTransform.rect;
        float h = timepiece ? 600 : 480;
        float appear = Ease((age - .12f) / .48f);
        Vector2 center = new Vector2(rect.center.x, rect.yMin + 18 + h * scale * .5f - 14 * (1 - appear));
        Quad(mesh, timepiece ? Watch : Note, center, 900 * scale, h * scale, Fade(Color.white, appear));
        if (timepiece) Hands(mesh, center);
        else DrawSun(mesh, center + new Vector2(-124, -15) * scale);
    }

    private void Hands(VertexHelper mesh, Vector2 center)
    {
        // 表盘印刷时向左倾斜了 0.071 弧度。指针最后停在日记的落笔时间。
        float hour = written.Hour % 12 + written.Minute / 60f;
        void Draw(float fraction, float length, float width, float start, Color tint)
        {
            float t = Ease((age - start) / .94f);
            var hand = Unit(.071f + Tau * (.25f - t * fraction)) * (length * scale);
            mesh.Line(center - hand * .18f, center + hand, width * scale, Fade(tint, t));
        }
        Draw(hour / 12, 94, 7, .42f, Ink);
        Draw(written.Minute / 60f, 129, 4.5f, .64f, Ink);
        Draw(1 + written.Second / 60f, 168, 2, .85f, Rust);
        float alpha = Ease((age - .42f) / .18f);
        mesh.Circle(center, 5 * scale, 4 * scale, Fade(Cream, alpha), Fade(Ink, alpha));
    }

    private void DrawSun(VertexHelper mesh, Vector2 center)
    {
        float t = age - .4f;
        if (t <= 0) return;
        Arc(mesh, center, new Vector2(80, 75) * scale, .32f, -Tau * Ease(t / .65f), 4 * scale, Rust);
        Arc(mesh, center + Vector2.left * 2 * scale, new Vector2(76, 74) * scale,
            -.58f, -Tau * Ease((t - .2f) / .72f), 2 * scale, Fade(Rust, .5f));
        for (int i = 0; i < 13; i++)
        {
            float f = Ease((t - .41f - i * .055f) / .15f);
            var direction = Unit(i * Tau / 13 + .32f);
            var start = center + new Vector2(94, 87) * direction * scale;
            mesh.Line(start, start + direction * ((24 + 25 * Noise(i)) * f * scale), 4.7f * scale, Fade(Rust, f));
        }
        float eyes = Ease((t - 1.08f) / .16f);
        for (int i = -1; i <= 1; i += 2)
        {
            var pos = center + new Vector2(26 * i, 8 + i * 4) * scale;
            mesh.Line(pos - Vector2.up * (7 * scale), pos + Vector2.up * (7 * scale), 7 * scale, Fade(Ink, eyes));
            for (int j = 0; j < 3; j++)
            {
                var p = center + new Vector2(i * (43 + 6 * j), -15 + 4 * i) * scale;
                mesh.Line(p, p + new Vector2(4, 8) * scale, 2.5f * scale, Fade(Rust, .64f * eyes));
            }
        }
        Arc(mesh, center + Vector2.down * 10 * scale, new Vector2(29, 20) * scale,
            -2.88f, 2.62f * Ease((t - 1.22f) / .39f), 4 * scale, Ink);
    }
}
