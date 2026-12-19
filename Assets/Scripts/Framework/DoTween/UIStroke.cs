using UnityEngine;
using UnityEngine.UI;

/// <summary>少量 UI 矢量装饰共用的线段、圆盘和圆环。</summary>
internal static class UIStroke
{
    internal static void Line(this VertexHelper mesh, Vector2 a, Vector2 b, float width, Color32 color)
    {
        Vector2 n = Vector2.Perpendicular((b - a).normalized) * width * .5f;
        int v = mesh.currentVertCount;
        mesh.AddVert(a + n, color, Vector2.zero);
        mesh.AddVert(b + n, color, Vector2.zero);
        mesh.AddVert(b - n, color, Vector2.zero);
        mesh.AddVert(a - n, color, Vector2.zero);
        mesh.AddTriangle(v, v + 1, v + 2);
        mesh.AddTriangle(v, v + 2, v + 3);
    }

    internal static void Circle(this VertexHelper mesh, Vector2 center, float radius, float edge,
        Color32 fill, Color32 border)
    {
        bool solid = fill.a != 0;
        int first = mesh.currentVertCount;
        if (solid) mesh.AddVert(center, fill, Vector2.zero);
        const int count = 48;
        for (int i = 0; i <= count; i++)
        {
            float a = Mathf.PI * 2 * i / count;
            Vector2 dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
            int v = mesh.currentVertCount;
            if (solid)
            {
                mesh.AddVert(center + dir * radius, fill, Vector2.zero);
                if (i != 0) mesh.AddTriangle(first, v, v - (edge > 0 ? 3 : 1));
            }
            if (edge <= 0) continue;
            int k = mesh.currentVertCount;
            mesh.AddVert(center + dir * radius, border, Vector2.zero);
            mesh.AddVert(center + dir * (radius + edge), border, Vector2.zero);
            if (i == 0) continue;
            int last = k - (solid ? 3 : 2);
            mesh.AddTriangle(k, k + 1, last + 1);
            mesh.AddTriangle(k, last + 1, last);
        }
    }
}
