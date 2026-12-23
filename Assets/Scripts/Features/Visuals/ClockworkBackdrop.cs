using UnityEngine;
using UnityEngine.UI;

/// <summary>两组齿轮按相同的齿距啮合，整体等比缩放，超出纸面的部分裁掉。</summary>
public sealed class ClockworkBackdrop : MotifGraphic
{
    public enum Surface { Opening, Loading, Page, Settings }

    private readonly struct Wheel
    {
        public readonly Vector2 Offset;
        public readonly float Size, Start, Ratio;
        public readonly Rect UV;

        public Wheel(int teeth, int x, int y, int size, float start, int direction, int u, int v)
        {
            Offset = new Vector2(x - 540, 960 - y);
            Size = size;
            Start = -start * Mathf.Deg2Rad;
            Ratio = -direction * 48f / teeth;
            UV = Region(u, v, size, size, 2048);
        }
    }

    private static readonly Wheel[] Wheels =
    {
        new Wheel(48, -65, 358, 938, 15.699f, 1, 1070, 4),
        new Wheel(30, 501, -52, 614, 55.4924f, -1, 4, 1072),
        new Wheel(16, 910, 48, 364, 104.2019f, 1, 1230, 1596),
        new Wheel(28, 1152, 370, 578, 197.4282f, -1, 632, 1072),
        new Wheel(24, 285, 1692, 512, 15.699f, 1, 1230, 1072),
        new Wheel(54, 991, 1639, 1056, 163.488f, -1, 4, 4)
    };

    private Surface surface;
    private float phase, elapsed;

    public static void Install(Transform background, Surface surface)
    {
        if (background == null || background.GetComponentInChildren<ClockworkBackdrop>(true) != null) return;
        if (!background.TryGetComponent<RectMask2D>(out _)) background.gameObject.AddComponent<RectMask2D>();
        var gears = Create<ClockworkBackdrop>(background, "Visuals/BrassWheels");
        gears.transform.SetAsFirstSibling();
        gears.surface = surface;
        gears.color = Fade(Color.white, surface == Surface.Opening ? .74f :
            surface == Surface.Loading ? .59f : surface == Surface.Settings ? .21f : .39f);
    }

    private void Update()
    {
        float dt = Mathf.Min(.07f, Time.unscaledDeltaTime);
        elapsed += dt;
        float speed = surface == Surface.Opening ? 19 + 10 * Mathf.Exp(-1.15f * elapsed) :
            surface == Surface.Loading ? 23 : 5.5f;
        phase += dt * speed * Mathf.Deg2Rad;
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        Rect area = rectTransform.rect;
        float scale = Mathf.Max(area.width / 1080, area.height / 1920);
        foreach (var wheel in Wheels)
        {
            float size = wheel.Size * scale;
            Quad(mesh, wheel.UV, area.center + wheel.Offset * scale, size, size, color,
                wheel.Start + phase * wheel.Ratio);
        }
    }
}
