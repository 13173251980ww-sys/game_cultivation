using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

// 从面板现有的字体和九宫格生成不拦截触摸的装饰。
internal static class UIAccent
{
    internal static readonly Color Gold = new Color32(255, 193, 115, 255);
    internal static readonly Color Cream = new Color32(255, 242, 215, 255);

    internal static Image Image(Transform parent, string name, Vector2 size, Color color, Sprite sprite = null)
    {
        var item = new GameObject(name, typeof(RectTransform)).AddComponent<Image>();
        item.rectTransform.SetParent(parent, false);
        item.rectTransform.sizeDelta = size;
        item.raycastTarget = false;
        item.color = color;
        item.sprite = sprite;
        return item;
    }

    internal static Text Label(Transform parent, string name, Font font, int size, Vector2 bounds)
    {
        var item = new GameObject(name, typeof(RectTransform)).AddComponent<Text>();
        item.rectTransform.SetParent(parent, false);
        item.rectTransform.sizeDelta = bounds;
        item.font = font;
        item.fontSize = size;
        item.color = Cream;
        item.alignment = TextAnchor.MiddleCenter;
        item.raycastTarget = false;
        item.supportRichText = false;
        item.resizeTextForBestFit = true;
        item.resizeTextMinSize = size * 2 / 3;
        item.resizeTextMaxSize = size;
        return item;
    }
}

internal sealed class UINotice
{
    private readonly RectTransform rect;
    private readonly Image icon;
    private readonly CanvasGroup group;
    private readonly Text label;
    private Text warning;
    private readonly Vector2 origin;
    private Sequence motion;
    internal bool IsVisible => rect.gameObject.activeSelf;

    internal UINotice(Transform parent, Image skin, Font font, Vector2 anchor, Vector2 position)
    {
        var box = UIAccent.Image(parent, "Notice", new Vector2(650, 111), Color.white, skin.sprite);
        box.type = skin.type;
        box.pixelsPerUnitMultiplier = skin.pixelsPerUnitMultiplier;
        rect = box.rectTransform;
        rect.anchorMin = rect.anchorMax = rect.pivot = anchor;
        rect.anchoredPosition = origin = position;
        group = DOTweenMgr.Group(rect);
        group.blocksRaycasts = false;
        icon = UIAccent.Image(rect, "Symbol", new Vector2(49, 49), UIAccent.Gold);
        icon.rectTransform.anchorMin = icon.rectTransform.anchorMax = new Vector2(0, .5f);
        icon.rectTransform.anchoredPosition = new Vector2(66, 0);
        label = UIAccent.Label(rect, "Content", font, 39, new Vector2(-148, 78));
        label.rectTransform.anchorMin = new Vector2(0, .5f);
        label.rectTransform.anchorMax = new Vector2(1, .5f);
        label.rectTransform.anchoredPosition = new Vector2(32, 0);
        rect.gameObject.SetActive(false);
    }

    internal void Show(string text, Sprite sprite, float hold = 1.65f)
    {
        Hide();
        label.text = text;
        icon.sprite = sprite;
        icon.enabled = sprite != null;
        if (sprite == null && warning == null)
        {
            warning = UIAccent.Label(icon.transform, "Warning", label.font, 61, new Vector2(67, 83));
            warning.text = "!";
            warning.color = label.color = new Color32(255, 177, 130, 255);
        }
        if (warning != null) warning.enabled = sprite == null;
        rect.sizeDelta = new Vector2(Mathf.Clamp(label.preferredWidth + 180, 436, 994), 111);
        rect.SetAsLastSibling();
        rect.gameObject.SetActive(true);
        rect.anchoredPosition = origin - Vector2.up * 17;
        group.alpha = 0;
        motion = DOTweenMgr.Instance.Timeline(rect);
        motion.Append(group.DOFade(1, .12f))
            .Join(rect.DOAnchorPos(origin, .2f).SetEase(Ease.OutCubic));
        if (hold > 0)
            motion.AppendInterval(hold)
                .Append(group.DOFade(0, .18f))
                .Join(rect.DOAnchorPos(origin + Vector2.up * 13, .18f))
                .OnComplete(() => rect.gameObject.SetActive(false));
        motion.OnKill(() => motion = null);
    }

    internal void Hide()
    {
        motion?.Kill();
        rect.gameObject.SetActive(false);
    }
}
