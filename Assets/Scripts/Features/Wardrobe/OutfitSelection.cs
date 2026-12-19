using UnityEngine;
using UnityEngine.UI;

/// <summary>已穿戴卡片的四个铜角与左上角勾选印记。</summary>
public sealed class OutfitSelection : MaskableGraphic
{
    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        Rect r = rectTransform.rect;
        Color gold = UIAccent.Gold;
        for (int i = 0; i < 4; i++)
        {
            int x = i % 2 == 0 ? 1 : -1;
            int y = i < 2 ? 1 : -1;
            Vector2 corner = new Vector2(x * (r.width / 2 + 2), y * (r.height / 2 + 2));
            mesh.Line(corner + Vector2.right * (2 * x), corner - Vector2.right * (x * 37), 5, gold);
            mesh.Line(corner, corner - Vector2.up * (y * 37), 5, gold);
        }
        Vector2 center = new Vector2(r.xMin + 60, r.yMax - 52);
        mesh.Circle(center, 30, 4, new Color32(40, 29, 17, 247), gold);
        mesh.Line(center + new Vector2(-15, 1), center + new Vector2(-4, -11), 6, gold);
        mesh.Line(center + new Vector2(-6, -11), center + new Vector2(15, 12), 6, gold);
    }
}
