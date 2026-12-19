using UnityEngine;
using UnityEngine.UI;

/// <summary>随纸面移动的窄折痕。边缘透明，不需要复制整张日记或生成贴图。</summary>
public sealed class PageFold : MaskableGraphic
{
    internal static PageFold Create(RectTransform paper)
    {
        var fold = new GameObject("PageFold", typeof(RectTransform)).AddComponent<PageFold>();
        var rect = fold.rectTransform;
        rect.SetParent(paper, false);
        rect.anchorMin = new Vector2(.5f, 0);
        rect.anchorMax = new Vector2(.5f, 1);
        rect.sizeDelta = new Vector2(242, -44);
        fold.raycastTarget = false;
        return fold;
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        Rect r = rectTransform.rect;
        void Column(float x, Color c)
        {
            int start = mesh.currentVertCount;
            c.a *= color.a;
            float pos = Mathf.Lerp(r.xMin, r.xMax, x);
            mesh.AddVert(new Vector2(pos, r.yMin), c, Vector2.zero);
            mesh.AddVert(new Vector2(pos, r.yMax), c, Vector2.zero);
            if (start == 0) return;
            mesh.AddTriangle(start - 2, start - 1, start);
            mesh.AddTriangle(start, start - 1, start + 1);
        }
        Column(0, new Color(.38f, .24f, .1f, 0));
        Column(.42f, new Color(.38f, .24f, .1f, .16f));
        Column(.52f, new Color(1, .96f, .88f, .28f));
        Column(1, new Color(1, .96f, .88f, 0));
    }
}
