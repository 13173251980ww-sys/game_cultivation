using DG.Tweening;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

/// <summary>在 BasePanel 的显示、隐藏与释放回调之间插入可中断的 UI 动效。</summary>
public abstract class TweenPanel : BasePanel
{
    protected RectTransform Layout { get; private set; }
    protected DOTweenMgr Motion => DOTweenMgr.Instance;
    protected MusicMgr Audio => MusicMgr.Instance;
    private Sequence transition;

    public override void ShowMe()
    {
        base.ShowMe();
        if (Layout != null) return;
        Layout = (RectTransform)transform.Find("Layout");
        if (Application.isMobilePlatform)
            ApplyInsets(Screen.safeArea, Screen.width, Screen.height);
        TouchRipple ripple = null;
        foreach (var control in GetComponentsInChildren<Selectable>(true))
        {
            if (!(control is Button || control is InputField)) continue;
            if (ripple == null) ripple = TouchRipple.Create(Layout);
            Motion.BindPress(control, ripple);
        }
    }

    // 保留背景铺满屏幕，只补足刘海和底部手势区超出既有留白的部分。
    internal void ApplyInsets(Rect safe, float width, float height)
    {
        if (safe.width <= 0 || safe.height <= 0 || width <= 0 || height <= 0) return;
        float scale = Mathf.Min(width / 1080f, height / 1920f);
        float top = Mathf.Max(0, (height - safe.yMax) / scale - 56);
        float bottom = Mathf.Max(0, safe.yMin / scale - 54);
        foreach (RectTransform child in Layout)
        {
            if (child.anchorMin.y == 1) child.anchoredPosition += Vector2.down * top;
            else if (child.anchorMax.y == 0) child.anchoredPosition += Vector2.up * bottom;
            else if (child.name == "DiaryPage")
            {
                child.offsetMax -= Vector2.up * top;
                child.offsetMin += Vector2.up * bottom;
            }
        }
    }

    protected Sequence BeginTransition()
    {
        transition?.Kill();
        transition = Motion.Timeline(this).OnKill(() => transition = null);
        return transition;
    }

    // 目标面板虽已加载，但须等仪表确认完成才真正入场。
    internal void HoldEntrance() => transition?.Pause();
    internal void Reveal() => transition?.Play();
    protected void FinishEntrance() => transition?.Complete();

    protected Sequence EnterPage(string title)
    {
        var seq = BeginTransition();
        Motion.Enter(seq, Layout.Find(title), 0, Vector2.left * 24);
        Motion.Enter(seq, Layout.Find("ExitButton"), .035f, Vector2.right * 22);
        return seq;
    }

    protected void LeavePage(RectTransform body, UnityAction callback)
    {
        PanelGroup.interactable = false;
        var seq = BeginTransition();
        seq.Join(PanelGroup.DOFade(0, .19f).SetEase(Ease.InOutSine));
        seq.Join(body.DOAnchorPosY(body.anchoredPosition.y - 32, .17f).SetEase(Ease.InQuad));
        seq.Join(body.DOScale(.965f, .17f).SetEase(Ease.InQuad));
        seq.OnComplete(() => base.HideMe(callback));
    }

    protected virtual void OnDisable() => transition?.Kill();
    protected virtual void OnDestroy() => transition?.Kill();
}
