using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public sealed class LoadingPanel : BasePanel
{
    internal void OpenFromMain<T>(MainPanel main) where T : BasePanel
    {
        StartCoroutine(Transition<T>(main));
    }

    private IEnumerator Transition<T>(MainPanel main) where T : BasePanel
    {
        var ui = UIMgr.Instance;
        var fill = GetControl<Image>("ProgressFill");
        var text = GetControl<Text>("ProgressText");
        fill.fillAmount = 0f;
        text.text = "000";
        yield return null;

        bool ready = false, failed = false;
        ui.ShowPanel<T>(E_UILayer.Middle, _ =>
        {
            main.HideMe();
            ready = true;
        }, () => failed = true);

        // 仪表表示转场进度，目标界面就绪后才允许走到终点。
        const float duration = 0.32f;
        float progress = 0f;
        while (!failed && progress < 1f)
        {
            progress = Mathf.MoveTowards(progress, ready ? 1f : 0.9f, Time.unscaledDeltaTime / duration);
            fill.fillAmount = progress;
            text.text = Mathf.RoundToInt(progress * 100).ToString("000");
            yield return null;
        }

        if (failed)
            main.ShowMe();

        ui.HidePanel<LoadingPanel>();
    }
}
