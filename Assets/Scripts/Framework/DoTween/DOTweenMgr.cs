using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>统一 UI 的时间基准、入场与按压反馈，所有动效跟随所属对象的生命周期。</summary>
public class DOTweenMgr : BaseMgr<DOTweenMgr>
{
    [UnityEngine.Scripting.Preserve]
    private DOTweenMgr() { }

    public Sequence Timeline(Component owner) => DOTween.Sequence().SetUpdate(true)
        .SetLink(owner.gameObject, LinkBehaviour.KillOnDisable);

    public static CanvasGroup Group(Component target)
    {
        if (!target.TryGetComponent<CanvasGroup>(out var group))
            group = target.gameObject.AddComponent<CanvasGroup>();
        return group;
    }

    public void Enter(Sequence sequence, Transform target, float at, Vector2 offset, float duration = .21f)
    {
        var rect = (RectTransform)target;
        var group = Group(rect);
        sequence.Insert(at, group.DOFade(1, duration * .8f).From(0));
        sequence.Insert(at, rect.DOAnchorPos(rect.anchoredPosition, duration)
            .From(rect.anchoredPosition + offset).SetEase(Ease.OutCubic));
    }

    public void BindPress(Selectable control, TouchRipple ripple)
    {
        var rect = (RectTransform)control.transform;
        Tween scale = null;
        void Press(bool down)
        {
            scale?.Kill();
            scale = rect.DOScale(down ? .94f : 1, down ? .065f : .13f)
                .SetEase(down ? Ease.OutQuad : Ease.OutCubic).SetUpdate(true)
                .SetLink(control.gameObject, LinkBehaviour.KillOnDisable)
                .OnKill(() =>
                {
                    scale = null;
                    if (rect != null && !rect.gameObject.activeInHierarchy) rect.localScale = Vector3.one;
                });
        }
        var ui = UIMgr.Instance;
        ui.AddCustomEventListener(control, EventTriggerType.PointerDown, data =>
        {
            if (!control.IsInteractable()) return;
            ripple.Play(data);
            if (control is Button) Press(true);
        });
        if (control is Button)
            ui.AddCustomEventListener(control, EventTriggerType.PointerUp, _ => Press(false));
    }

    // 与视频里辉光管逐位锁定的四下轻响对应。
    public void Dial(Sequence seq, float at)
    {
        const string sound = "ButtonConfirm";
        seq.InsertCallback(at + .025f, () => MusicMgr.Instance.PlaySound(sound, .22f, 1.1f));
        seq.InsertCallback(at + .084f, () => MusicMgr.Instance.PlaySound(sound, .24f, 1.28f));
        seq.InsertCallback(at + .16f, () => MusicMgr.Instance.PlaySound(sound, .26f, 1.46f));
        seq.InsertCallback(at + .257f, () => MusicMgr.Instance.PlaySound(sound, .28f, 1.64f));
    }
}
