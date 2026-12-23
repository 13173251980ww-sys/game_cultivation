using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

/// <summary>进度表先走到 90%，等 Addressables 确认目标面板已创建后才允许显示 100%。</summary>
public sealed class LoadingPanel : TweenPanel
{
    private static bool warmed;
    private readonly List<Transform> traces = new List<Transform>();
    private Image fill;
    private Text digits;
    private int lastNumber;
    private float elapsed;

    public void OpenFromMain<T>(MainPanel main) where T : BasePanel
    {
        fill = GetControl<Image>("ProgressFill");
        digits = GetControl<Text>("ProgressText");
        var gauge = (RectTransform)Layout.Find("LoadingGauge");
        ClockworkBackdrop.Install(Layout.Find("Background"), ClockworkBackdrop.Surface.Loading);
        InstrumentLights.Attach(gauge, fill);
        foreach (Transform item in gauge)
            if (item.name == "Hub" || item.name.StartsWith("Trace", System.StringComparison.Ordinal))
                traces.Add(item);
        lastNumber = -1;
        SetProgress(0);
        var seq = BeginTransition();
        seq.Append(PanelGroup.DOFade(1, .125f).From(0));
        seq.Join(gauge.DOScale(1, .22f).From(.93f).SetEase(Ease.OutCubic));
        Motion.Dial(seq, .03f);
        StartCoroutine(Transition<T>(main, gauge));
    }

    private IEnumerator Transition<T>(MainPanel main, RectTransform gauge) where T : BasePanel
    {
        var ui = UIMgr.Instance;
        float duration = warmed ? .32f : .57f;
        bool started = false, failed = false;
        BasePanel target = null;
        while (!failed && (elapsed < duration || target == null ||
                           (target is BattlePanel battle && !battle.Ready)))
        {
            elapsed += Mathf.Min(Time.unscaledDeltaTime, .07f);
            float t = Mathf.Clamp01(elapsed / duration);
            SetProgress(.90f * (1 - Mathf.Pow(1 - t, 2.4f)));
            for (int i = 0; i < traces.Count; i++)
                traces[i].localScale = new Vector3(1, 1 + .38f * Mathf.Sin(elapsed * 21 + i * .85f), 1);
            if (!started && elapsed >= .13f)
            {
                started = true;
                ui.ShowPanel<T>(E_UILayer.Middle, panel =>
                {
                    target = panel;
                    if (panel is TweenPanel animated) animated.HoldEntrance();
                    if (panel is BattlePanel) Audio.PauseBKMusic();
                    main.HideMe();
                }, () => failed = true);
            }
            yield return null;
        }

        if (failed)
        {
            main.ShowMe();
            UIError.PageLoadFailed.Show();
        }
        else
        {
            warmed = true;
            Audio.PlaySound("ButtonBack", .53f, 1.43f);
            yield return DOVirtual.Float(.9f, 1, .09f, SetProgress).SetEase(Ease.OutQuad)
                .SetUpdate(true).SetLink(gameObject).WaitForCompletion();
            yield return new WaitForSecondsRealtime(.055f);
        }

        if (target is TweenPanel page) page.Reveal();
        var exit = BeginTransition();
        exit.Append(PanelGroup.DOFade(0, .115f));
        exit.Join(gauge.DOScale(.97f, .115f));
        exit.OnComplete(() => ui.HidePanel<LoadingPanel>());
    }

    private void SetProgress(float progress)
    {
        fill.fillAmount = progress;
        int percent = Mathf.RoundToInt(progress * 100);
        if (percent == lastNumber) return;
        lastNumber = percent;
        digits.text = percent.ToString("000");
    }
}
