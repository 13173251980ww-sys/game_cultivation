using UnityEngine;
using UnityEngine.UI;

/// <summary>沿用现有太阳图标的颜色和尺寸，其他天气用 UGUI 线段绘制。</summary>
public sealed class WeatherSymbol : MaskableGraphic
{
    private string condition;

    internal static WeatherSymbol Create(Image original)
    {
        var symbol = new GameObject("WeatherSymbol", typeof(RectTransform)).AddComponent<WeatherSymbol>();
        var rect = symbol.rectTransform;
        rect.SetParent(original.transform, false);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.sizeDelta = Vector2.zero;
        symbol.raycastTarget = false;
        symbol.color = original.color;
        return symbol;
    }

    internal void SetCondition(string text)
    {
        condition = text;
        enabled = text != null && text != "晴";
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        void Line(Vector2 a, Vector2 b) => mesh.Line(a, b, 2.9f, color);
        if (condition == "雪")
        {
            for (int i = 0; i < 6; i++)
            {
                float angle = Mathf.PI * i / 3;
                var axis = new Vector2(Mathf.Sin(angle), Mathf.Cos(angle));
                Line(Vector2.zero, axis * 18);
                var edge = Vector2.Perpendicular(axis) * 5;
                Line(axis * 8, axis * 13 + edge);
                Line(axis * 8, axis * 13 - edge);
            }
            return;
        }

        Vector2[] cloud = { new Vector2(-11,-2), new Vector2(-16,1), new Vector2(-17,6),
            new Vector2(-14,10), new Vector2(-9,11), new Vector2(-6,16), new Vector2(0,18),
            new Vector2(6,15), new Vector2(9,10), new Vector2(14,9), new Vector2(17,5),
            new Vector2(16,1), new Vector2(12,-2), new Vector2(-11,-2) };
        for (int i = 1; i < cloud.Length; i++) Line(cloud[i-1], cloud[i]);
        if (condition == "阴" || condition == "多云") return;
        if (condition == "雾")
        {
            Line(new Vector2(-15,-8), new Vector2(14,-8));
            Line(new Vector2(-10,-14), new Vector2(11,-14));
        }
        else if (condition == "雷雨")
        {
            Line(new Vector2(2,0), new Vector2(-4,-9));
            Line(new Vector2(-4,-9), new Vector2(4,-9));
            Line(new Vector2(4,-9), new Vector2(-3,-18));
        }
        else for (int i = -1; i <= 1; i++)
            Line(new Vector2(i*9+2,-7), new Vector2(i*9-2,-16));
    }
}
