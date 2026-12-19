using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>在实际触点绘制光圈。每个可交互面板只复用一个实例。</summary>
public sealed class TouchRipple : MaskableGraphic
{
    private Tween pulse;
    private float progress;

    internal static TouchRipple Create(RectTransform parent)
    {
        var item = new GameObject("TouchRipple", typeof(RectTransform)).AddComponent<TouchRipple>();
        item.rectTransform.SetParent(parent, false);
        item.rectTransform.sizeDelta = new Vector2(152, 152);
        item.raycastTarget = false;
        item.enabled = false;
        return item;
    }

    internal void Play(BaseEventData data)
    {
        if (!(data is PointerEventData tap) || tap.button != PointerEventData.InputButton.Left) return;
        var parent = (RectTransform)rectTransform.parent;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, tap.position,
                tap.pressEventCamera, out Vector2 point)) return;
        pulse?.Kill();
        rectTransform.SetAsLastSibling();
        rectTransform.localPosition = point;
        progress = 0;
        enabled = true;
        pulse = DOVirtual.Float(0, 1, .285f, t =>
        {
            progress = t;
            SetVerticesDirty();
        }).SetEase(Ease.Linear).SetUpdate(true).SetLink(gameObject, LinkBehaviour.KillOnDisable)
          .OnKill(() =>
          {
              pulse = null;
              if (this != null) enabled = false;
          });
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        float opacity = Mathf.Min(Mathf.Clamp01(progress / .15f), Mathf.Clamp01((1 - progress) / .62f));
        float radius = 22 + 48 * progress * (2 - progress);
        var tint = new Color(1, .94f, .83f, .46f * opacity);
        mesh.Circle(Vector2.zero, 23, 0, tint, Color.clear);
        tint.a = opacity * (.85f - progress * .38f);
        mesh.Circle(Vector2.zero, radius, 2.6f, Color.clear, tint);
    }
}
