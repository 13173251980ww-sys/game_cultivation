using UnityEngine;
using UnityEngine.UI;

/// <summary>扫光按照实际的卡片坐标错峰运行，换装成功才出现蓝蝶。</summary>
public sealed class WardrobeGlow : MotifGraphic
{
    private RectTransform[] cards;
    private RectTransform chosen, equipped;
    private float elapsed, selectedAt = -10;

    public static WardrobeGlow Install(RectTransform grid)
    {
        var layer = Create<WardrobeGlow>(grid.parent);
        layer.transform.SetSiblingIndex(grid.GetSiblingIndex() + 1);
        layer.cards = new RectTransform[grid.childCount];
        for (int i = 0; i < grid.childCount; i++)
            layer.cards[i] = (RectTransform)grid.GetChild(i);
        return layer;
    }

    public void Mark(RectTransform card, bool animate)
    {
        equipped = card;
        if (!animate) return;
        chosen = card;
        selectedAt = elapsed;
    }

    private void Update()
    {
        elapsed += Mathf.Min(Time.unscaledDeltaTime, .075f);
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        if (cards == null) return;
        for (int i = 0; i < cards.Length; i++)
        {
            var card = cards[i];
            if (card == null || !card.gameObject.activeInHierarchy) continue;
            float t = Mathf.Repeat(elapsed + 7.5f - .31f - i * .11f, 7.5f) / .46f;
            var pos = CenterOf(card);
            float width = card.rect.width;
            float height = card.rect.height;
            if (t < 1)
            {
                float a = Mathf.Sin(t * Mathf.PI);
                var point = pos + new Vector2(width * (.84f * t - .42f), 19);
                Quad(mesh, Halo, point, 97, height, Fade(Cream, .30f * a), -.36f);
                Quad(mesh, Halo, point, 32, height * .95f, Fade(Cream, .30f * a), -.36f);
                Glint(mesh, point + Vector2.up * (height * .35f), 17, Gold, .93f * a);
            }
            if (card == equipped)
            {
                var top = pos + new Vector2(width * .4f, height * .4f);
                Glint(mesh, top, 23, Gold, .54f + .42f * Mathf.Cos(elapsed * 4), elapsed * .4f);
                Quad(mesh, Halo, pos - Vector2.up * (height * .4f), width * .96f, 52, Fade(Gold, .29f));
            }
        }
        float age = elapsed - selectedAt;
        if (chosen == null || age > 1.4f) return;
        var origin = CenterOf(chosen);
        for (int j = 0; j < 16; j++)
        {
            float t = age - j * .018f;
            float a = Envelope(t, 1.09f, .12f, .52f);
            if (a == 0) continue;
            var p = origin + Unit(j * 2.4f + t * .4f) * new Vector2(211, 149) * (.45f + .77f * Ease(t * 1.4f))
                + Vector2.up * (94 * t);
            if (j % 5 == 0)
                Quad(mesh, Wings, p, 47 * (.25f + Mathf.Abs(Mathf.Sin(t * 9))), 38, Fade(Color.white, a), Mathf.Cos(t * 4 + j));
            else Glint(mesh, p, 13, Ice, a, t);
        }
    }
}
