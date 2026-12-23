using UnityEngine;
using UnityEngine.UI;

/// <summary>位于房间和 Live2D 角色之间，光束、浮尘和夜空共用背景已有的昼夜淡入进度。</summary>
public sealed class RoomAtmosphere : MotifGraphic
{
    private Graphic night;
    private float elapsed, stars;

    public static void Install(Graphic character, Graphic nightBackground)
    {
        var layer = Create<RoomAtmosphere>(character.transform.parent);
        layer.transform.SetSiblingIndex(character.transform.GetSiblingIndex());
        layer.night = nightBackground;
    }

    private void Update()
    {
        float dt = Mathf.Min(.08f, Time.unscaledDeltaTime);
        elapsed += dt;
        stars = Night > 0 ? stars + dt : 0;
        SetVerticesDirty();
    }

    private float Night => night != null && night.isActiveAndEnabled ? night.color.a : 0;

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        Rect r = rectTransform.rect;
        float scale = Mathf.Min(r.width / 1080, r.height / 1920);
        Vector2 window = new Vector2(r.xMin + 125 * scale, r.center.y + 485 * scale);
        float t = elapsed;
        Color light = Color.Lerp(new Color32(255, 209, 123, 255), new Color32(135, 181, 255, 255), Night);
        float strength = .94f + .06f * Mathf.Sin(t * 1.8f);
        Quad(mesh, Halo, window, 930 * scale, 1280 * scale, Fade(light, strength * .29f));
        for (int i = 0; i < 3; i++)
        {
            var origin = window + new Vector2(-30 * i, 113 - 137 * i) * scale;
            float angle = -.94f + .023f * Mathf.Sin(t * .56f) - i * .095f;
            Quad(mesh, Halo, origin + Unit(angle) * 327 * scale, 1730 * scale,
                (i == 1 ? 92 : 265) * scale, Fade(light, strength * (.24f - .14f * Night)), angle);
        }

        for (int i = 0; i < 49; i++)
        {
            float f = Mathf.Repeat(Noise(127 + i) + t * (.047f + .081f * Noise(i + 73)), 1);
            float x = Noise(i) * (i % 4 == 0 ? r.width : .42f * r.width);
            float y = (.12f + .81f * f) * r.height;
            Vector2 p = r.min + new Vector2(x + 27 * scale * Mathf.Sin(t * .9f + i * 3), y);
            float size = (3 + Noise(i + 30) * 10) * scale;
            float bright = Mathf.Sin(f * Mathf.PI) * (.5f + .32f * Mathf.Sin(t * 2.15f + i));
            Quad(mesh, Halo, p, size * 3, size * 3, Fade(light, bright * .75f));
            Quad(mesh, Halo, p, size * .87f, size * .87f, Fade(Cream, bright));
            if (i % 6 == 0) Glint(mesh, p, size, light, bright, .4f * t);
        }
        if (Night <= 0) return;
        for (int i = 0; i < 15; i++)
        {
            var p = window + new Vector2(183 * Noise(i + 74) - 99, 438 * Noise(i) - 193) * scale;
            Glint(mesh, p, (3 + 7 * Noise(i + 61)) * scale, Ice,
                Night * (.48f + .4f * Mathf.Sin(i + t * 2.5f)), .26f);
        }
        float age = Mathf.Repeat(stars, 8.6f) - .68f;
        if (age < 0 || age > .85f) return;
        float a = Envelope(age, .85f, .17f, .26f) * Night;
        Vector2 head = window + new Vector2(70 - 195 * age, 182 - 244 * age) * scale;
        Vector2 dir = new Vector2(.615f, .788f);
        for (int i = 0; i < 12; i++)
            mesh.Line(head + dir * (i * 8 * scale), head + dir * ((i + 1) * 8 * scale),
                2.4f * scale, Fade(Ice, a * (1 - i / 12f)));
        Glint(mesh, head, 12 * scale, Ice, a, .19f);
    }
}
