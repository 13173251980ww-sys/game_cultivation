using UnityEngine;
using UnityEngine.UI;

/// <summary>光点跟随表针或真实加载进度。刻度与数字仍由原面板绘制。</summary>
public sealed class InstrumentLights : MotifGraphic
{
    private OpeningDial dial;
    private Image fill;
    private float elapsed;

    public static void Attach(Transform face, Image progress = null)
    {
        var lights = Create<InstrumentLights>(face);
        lights.dial = face.GetComponent<OpeningDial>();
        lights.fill = progress;
    }

    private void LateUpdate()
    {
        elapsed += Mathf.Min(Time.unscaledDeltaTime, .05f);
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        var center = rectTransform.rect.center;
        float progress = fill != null ? fill.fillAmount : dial != null ? dial.Revolution : 0;
        float angle = (.25f - progress) * Tau;
        float pulse = .8f + .2f * Mathf.Sin(5 * elapsed);
        float radius = fill == null ? 411 : 354;
        Quad(mesh, Halo, center, 733, 339, Fade(Amber, .14f * pulse));
        Orbit(mesh, center, radius, angle, 1.03f, Amber, 39);
        Orbit(mesh, center, 470, 3.54f + elapsed * 1.38f, -1.23f, Ice, 18);
        Orbit(mesh, center, 458, -1.34f - elapsed * .82f, .62f, Gold, 14);
        for (int i = 0; i < 40; i++)
        {
            float t = Mathf.Repeat(Noise(i) + elapsed * (.18f + Noise(91 + i) * .19f), 1);
            float a = Noise(51 + i) * Tau - t * .4f;
            Vector2 pos = center + Unit(a) * Mathf.Lerp(425, 915, t);
            float r = 2 + 8 * Noise(i + 99);
            Glint(mesh, pos, r, i % 3 == 0 ? Ice : Gold, .8f * Mathf.Sin(t * Mathf.PI), t);
        }
    }

    private static void Orbit(VertexHelper mesh, Vector2 center, float radius, float angle, float sweep,
        Color tint, float size)
    {
        var pos = center + Unit(angle) * radius;
        Arc(mesh, center, Vector2.one * radius, angle, sweep, 3, Fade(tint, .93f), true);
        Glint(mesh, pos, size, tint, .9f, angle);
        Quad(mesh, Halo, pos, size * 5, size * .4f, Fade(Cream, .62f));
    }
}
