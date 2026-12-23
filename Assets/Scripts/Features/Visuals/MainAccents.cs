using UnityEngine;
using UnityEngine.UI;

/// <summary>由消息、好感与换装的实际事件触发。所有短动效结束后停止重建网格。</summary>
public sealed class MainAccents : MotifGraphic
{
    private RectTransform icon, send, mail;
    private float pulse = 5, outfit = 5, flight = 5, reply = 5;

    public static MainAccents Install(RectTransform layout)
    {
        var layer = Create<MainAccents>(layout);
        layer.icon = (RectTransform)layout.Find("AffinityMeter/Heart");
        return layer;
    }

    public void Affinity() => pulse = 0;
    public void Dress() => outfit = 0;
    public void Send(RectTransform button, RectTransform envelope)
    {
        send = button;
        mail = envelope;
        flight = 0;
    }
    public void Receive(RectTransform envelope)
    {
        mail = envelope;
        reply = 0;
    }

    private void Update()
    {
        if (pulse > 1 && outfit > 2.55f && flight > .78f && reply > 1) return;
        float dt = Mathf.Min(Time.unscaledDeltaTime, .065f);
        pulse += dt;
        outfit += dt;
        flight += dt;
        reply += dt;
        SetVerticesDirty();
    }

    protected override void OnDisable()
    {
        pulse = outfit = flight = reply = 5;
        base.OnDisable();
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        if (pulse < 1 && icon != null)
        {
            var p = CenterOf(icon);
            Quad(mesh, Halo, p, 232, 149, Fade(Amber, .7f * (1 - pulse)));
            for (int i = 0; i < 8; i++)
            {
                float t = pulse - .04f * i;
                float a = Envelope(t, .72f, .09f, .34f);
                var point = p + Unit(-.3f - i * .39f) * (29 + 104 * Ease(t * 1.5f));
                if (i % 2 == 0)
                    Quad(mesh, Heart, point, 25, 25, Fade(new Color32(255, 157, 116, 255), a), .28f * Mathf.Sin(i + t * 6));
                else Glint(mesh, point, 13, Gold, a, t);
            }
        }
        if (flight < .78f && send != null && mail != null)
        {
            Vector2 start = CenterOf(send);
            Vector2 end = CenterOf(mail);
            Vector2 point = start;
            for (int i = 0; i < 22; i++)
            {
                float t = Ease((flight - i * .009f) / .58f);
                Vector2 p = Vector2.Lerp(start, end, t) + Vector2.up * (514 * t * (1 - t));
                float a = Envelope(flight, .78f, .08f, .19f);
                if (i == 0)
                {
                    Quad(mesh, Halo, p, 127, 107, Fade(Gold, .53f * a));
                    Quad(mesh, Letter, p, 62, 41, Fade(Cream, a), .35f * (2 * t - 1));
                }
                else mesh.Line(point, p, 3, Fade(Gold, a * (1 - i / 22f)));
                point = p;
            }
        }
        if (reply < 1 && mail != null)
        {
            Vector2 origin = CenterOf(mail);
            for (int i = 0; i < 11; i++)
            {
                float t = reply - i * .025f;
                var p = origin + Unit(i * .25f) * (24 + 99 * Ease(t * 1.54f));
                Glint(mesh, p, 11 + i % 3 * 3, Gold, Envelope(t, .74f, .1f, .43f), t);
            }
        }
        if (outfit < 2.55f) Butterflies(mesh);
    }

    private void Butterflies(VertexHelper mesh)
    {
        Rect rect = rectTransform.rect;
        float size = Mathf.Min(rect.width / 1080, rect.height / 1920);
        for (int i = 0; i < 7; i++)
        {
            float t = (outfit - .1f * i) / 1.94f;
            float a = Envelope(t, 1, .18f, .34f);
            if (a == 0) continue;
            float side = i % 2 == 0 ? 1 : -1;
            float theta = t * 6 + i * 2;
            Vector2 p = rect.center + new Vector2(side * (289 + 115 * Mathf.Sin(theta) + 73 * t),
                -712 + t * 1400 + 60 * Mathf.Cos(i)) * size;
            float w = (60 + 31 * Noise(i)) * size;
            float flap = .19f + .81f * Mathf.Abs(Mathf.Sin(t * 16 + i));
            Quad(mesh, Halo, p, 2.8f * w, 2.8f * w, Fade(Ice, .34f * a));
            Quad(mesh, Wings, p, w * flap, w * .67f, Fade(Color.white, a), -.47f * side * Mathf.Cos(theta));
            for (int j = 0; j < 4; j++)
                Glint(mesh, p + new Vector2(Mathf.Sin(j * 15 + theta) * 41, -47 - 33 * j) * size,
                    (11 - 2 * j) * size, Ice, a * (1 - j * .18f), t * 3);
        }
    }
}
