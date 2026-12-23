using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>跟随真实焦点，键盘与触摸走同一条路径。</summary>
public sealed class InputFeedback : MonoBehaviour, ISelectHandler, IDeselectHandler
{
    private Image line, icon, background, accent;
    private RawImage glint;
    private Text label;
    private Transform wave;
    private Color original, iconBase;
    private Sequence focus, pulse;
    private float nextTypingSound;
    private bool focused;

    public void Bind(InputField field, Image glyph, Text heading = null)
    {
        icon = glyph;
        label = heading;
        bool chat = heading == null;
        if (Application.isMobilePlatform)
        {
            var container = chat ? transform.parent : transform.parent.parent;
            if (!container.TryGetComponent<KeyboardInset>(out _))
                container.gameObject.AddComponent<KeyboardInset>();
        }
        background = chat ? field.GetComponent<Image>() : transform.Find("Background").GetComponent<Image>();
        original = background.color;
        if (icon != null) iconBase = icon.color;
        line = UIAccent.Image(transform, "FocusLine", new Vector2(chat ? -38 : -56, chat ? 3 : 4), UIAccent.Gold);
        var r = line.rectTransform;
        r.anchorMin = new Vector2(0, .5f);
        r.anchorMax = new Vector2(1, .5f);
        r.pivot = new Vector2(0, .5f);
        r.anchoredPosition = new Vector2(chat ? 19 : 28, chat ? -46 : -51);
        var glow = new GameObject("FocusGlow", typeof(RectTransform), typeof(CanvasRenderer));
        glint = glow.AddComponent<RawImage>();
        glint.raycastTarget = false;
        glint.texture = Resources.Load<Texture2D>("Visuals/LightMotifs");
        glint.uvRect = new Rect(0, .5f, .5f, .5f);
        var tip = glint.rectTransform;
        tip.SetParent(r, false);
        tip.anchorMin = tip.anchorMax = new Vector2(1, .5f);
        tip.sizeDelta = new Vector2(122, 49);
        tip.anchoredPosition = Vector2.zero;
        if (!chat)
        {
            accent = UIAccent.Image(transform.parent, "FocusAccent", new Vector2(5, 37), UIAccent.Gold);
            accent.rectTransform.anchoredPosition = new Vector2(-403, 76);
            wave = transform.Find("Wave");
            field.onValueChanged.AddListener(Typed);
        }
        Paint(0);
    }

    private void Typed(string value)
    {
        if (!focused || value.Length == 0 || Time.unscaledTime < nextTypingSound) return;
        nextTypingSound = Time.unscaledTime + .13f;
        MusicMgr.Instance.PlaySound("ButtonConfirm", .17f, 1.46f);
        if (wave != null) Wave();
    }

    public void OnSelect(BaseEventData data)
    {
        if (line == null) return;
        focused = true;
        MusicMgr.Instance.PlaySound("ButtonConfirm", .38f, 1.28f);
        Animate(true);
        if (wave != null) Wave();
    }

    public void OnDeselect(BaseEventData data)
    {
        if (!focused) return;
        focused = false;
        Animate(false);
    }

    private void Animate(bool on)
    {
        focus?.Kill();
        focus = DOTweenMgr.Instance.Timeline(this);
        focus.Append(DOVirtual.Float(line.color.a, on ? 1 : 0, on ? .18f : .115f, Paint)
            .SetEase(Ease.OutCubic));
        if (icon != null)
        {
            if (on) focus.Join(icon.transform.DOScale(1, .21f).From(1.13f));
            else focus.Join(icon.transform.DOScale(1, .115f));
        }
        focus.OnKill(() => focus = null);
    }

    private void Paint(float t)
    {
        line.color = new Color(1, .76f, .45f, t);
        line.transform.localScale = new Vector3(t, 1, 1);
        glint.color = new Color(1, .69f, .31f, t * (.55f + .43f * Mathf.Sin(t * Mathf.PI)));
        if (label != null)
        {
            label.color = Color.Lerp(new Color32(255, 232, 193, 255), UIAccent.Gold, t);
            accent.transform.localScale = new Vector3(1, t, 1);
            background.color = Color.Lerp(original, new Color32(47, 35, 22, 241), t);
        }
        if (icon != null) icon.color = Color.Lerp(iconBase, new Color32(255, 221, 157, 255), t);
    }

    private void Wave()
    {
        pulse?.Kill();
        pulse = DOTweenMgr.Instance.Timeline(this);
        pulse.Append(DOVirtual.Float(0, 1, .7f, t =>
        {
            int i = 0;
            foreach (Transform bar in wave)
            {
                float height = 1 + .55f * (1 - t) * Mathf.Sin(t * 15 + i++ * 1.2f);
                bar.localScale = new Vector3(1, height, 1);
            }
        }).SetEase(Ease.Linear)).OnKill(() => pulse = null);
    }

    private void OnDisable()
    {
        focused = false;
        focus?.Kill();
        pulse?.Kill();
        if (line == null) return;
        Paint(0);
        if (icon != null) icon.transform.localScale = Vector3.one;
        if (wave != null)
            foreach (Transform bar in wave) bar.localScale = Vector3.one;
    }
}
