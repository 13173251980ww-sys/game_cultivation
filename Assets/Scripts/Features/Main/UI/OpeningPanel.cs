using System;
using System.Collections;
using System.Globalization;
using DG.Tweening;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>启动时先显示本地时钟，跨场景遮住主面板和 Live2D 异步加载的首帧。</summary>
public sealed class OpeningPanel : MonoBehaviour
{
    private const string MainScene = "MainScene";
    private const int LastStep = 16;
    private const float FirstFrameTimeout = 15f;

    [SerializeField] private CanvasGroup backdrop;
    [SerializeField] private CanvasGroup dial;
    [SerializeField] private Text date;
    [SerializeField] private RectTransform clock;
    [SerializeField] private Text digits;
    [SerializeField] private Button retry;

    private MainPanel main;
    private int lastStep = -1;
    private float nextTick;
    private bool retryRequested;

    // 直接在 MainScene 点播放也使用同一份开场预制体。正常启动由 OpeningScene 持有实例。
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void PlayFromMainScene()
    {
        if (SceneManager.GetActiveScene().name == MainScene)
            Instantiate(Resources.Load<OpeningPanel>("UI/OpeningPanel"));
    }

    private void Awake()
    {
        DontDestroyOnLoad(gameObject);
        ClockworkBackdrop.Install(backdrop.transform.Find("InstrumentField"), ClockworkBackdrop.Surface.Opening);
        InstrumentLights.Attach(dial.transform);
        retry.onClick.AddListener(() => retryRequested = true);
        retry.GetComponentInChildren<Text>(true).text = UIError.PageLoadFailed.Message();
        UpdateClock(0);
    }

    private IEnumerator Start()
    {
        var intro = DOTweenMgr.Instance.Timeline(this);
        intro.Append(dial.transform.DOScale(1f, .72f).From(.87f).SetEase(Ease.OutCubic));
        intro.Join(dial.DOFade(1, .32f).From(.15f));
        intro.Join(clock.DOScale(clock.localScale, .44f).From(clock.localScale * .87f).SetEase(Ease.OutCubic));
        intro.Join(DOVirtual.Int(0, LastStep, .78f, UpdateClock).SetEase(Ease.Linear));
        intro.Insert(.14f, date.DOFade(1, .34f).From(0));
        DOTweenMgr.Instance.Dial(intro, .27f);
        intro.AppendInterval(.44f);

        // 先交付一帧完全不依赖 Addressables 的画面，再开始主场景加载。
        yield return null;
        if (SceneManager.GetActiveScene().name != MainScene)
        {
            bool loaded = false;
            SceneMgr.Instance.LoadSceneAsync(MainScene, () => loaded = true);
            while (!loaded) yield return null;
        }

        yield return LoadMainPanel();
        while (intro.IsActive() && !intro.IsComplete()) yield return null;
        yield return null;
        Reveal();
    }

    private IEnumerator LoadMainPanel()
    {
        var ui = UIMgr.Instance;
        while (true)
        {
            bool failed = false;
            ui.ShowPanel<MainPanel>(E_UILayer.Bottom, panel =>
            {
                main = panel;
                main.HoldEntrance();
                main.GetComponent<CanvasGroup>().interactable = false;
            }, () => failed = true);

            while (!failed && main == null) yield return null;
            // 资源成功实例化后，还要等本机换装和两张 Cubism 网格真正提交给 CanvasRenderer。
            double deadline = Time.realtimeSinceStartupAsDouble + FirstFrameTimeout;
            while (main != null && !main.FirstFrameReady && Time.realtimeSinceStartupAsDouble < deadline)
                yield return null;
            if (main != null && main.FirstFrameReady) yield break;

            if (main != null) ui.HidePanel<MainPanel>();
            main = null;
            retryRequested = false;
            retry.gameObject.SetActive(true);
            while (!retryRequested) yield return null;
            retry.gameObject.SetActive(false);
        }
    }

    private void Update()
    {
        // 等待资源或用户重试时也保持设备时间。
        if (lastStep == LastStep && Time.unscaledTime >= nextTick) UpdateClock(LastStep);
    }

    private void UpdateClock(int step)
    {
        if (step == lastStep && step != LastStep) return;
        lastStep = step;
        var now = DateTime.Now;
        if (step == 0 || step == LastStep)
        {
            nextTick = Time.unscaledTime + .5f;
            date.text = now.ToString("yyyy.MM.dd", CultureInfo.InvariantCulture);
            digits.text = step == 0 ? "00:00" : now.ToString("HH:mm", CultureInfo.InvariantCulture);
            return;
        }

        // 四个辉光管依次停稳。滚动期间也只显示 24 小时制范围内的数字。
        int Roll(int value, int radix, int stop) => (value + 7 * Mathf.Max(0, stop - step)) % radix;
        int tens = Roll(now.Hour / 10, 3, 7);
        int hour = tens * 10 + Roll(now.Hour % 10, tens == 2 ? 4 : 10, 10);
        int minute = Roll(now.Minute / 10, 6, 13) * 10 + Roll(now.Minute % 10, 10, LastStep);
        digits.text = string.Format(CultureInfo.InvariantCulture, "{0:00}:{1:00}", hour, minute);
    }

    private void Reveal()
    {
        // 用最终布局（包括手机安全区）计算落点。到位前隐藏主界面的同一只时钟。
        Canvas.ForceUpdateCanvases();
        var target = main.Clock;
        var targetGroup = DOTweenMgr.Group(target);
        targetGroup.alpha = 0;
        Vector2 start = clock.localPosition;
        var parent = (RectTransform)clock.parent;
        var from = target.GetComponentInParent<Canvas>().rootCanvas;
        var to = clock.GetComponentInParent<Canvas>().rootCanvas;
        // 两个 Canvas 可能使用不同的相机、平面距离和缩放。经屏幕坐标对齐中心和宽度。
        Vector2 Project(Vector2 point)
        {
            var screen = RectTransformUtility.WorldToScreenPoint(
                from.renderMode == RenderMode.ScreenSpaceOverlay ? null : from.worldCamera, target.TransformPoint(point));
            RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, screen,
                to.renderMode == RenderMode.ScreenSpaceOverlay ? null : to.worldCamera, out var local);
            return local;
        }
        float startScale = clock.localScale.x;
        float width = clock.rect.width;
        UpdateClock(LastStep);

        var exit = DOTweenMgr.Instance.Timeline(this);
        exit.Append(dial.DOFade(0, .31f));
        exit.Join(date.DOFade(0, .11f));
        exit.Join(dial.transform.DOScale(1.16f, .37f).SetEase(Ease.OutQuad));
        exit.Insert(.22f, backdrop.DOFade(0, .48f).SetEase(Ease.InOutSine));
        exit.Insert(.035f, DOVirtual.Float(0, 1, .72f, t =>
        {
            Vector2 destination = Project(target.rect.center);
            Vector2 edge = Project(target.rect.center + Vector2.right * (target.rect.width / 2));
            float scale = Vector2.Distance(edge, destination) * 2 / width;
            // 先向左收，再落到顶部，避免时钟从角色眼前穿过。
            float left = 1 - (1 - t) * (1 - t) * (1 - t);
            clock.localPosition = new Vector2(Mathf.Lerp(start.x, destination.x, left),
                Mathf.Lerp(start.y, destination.y, t));
            clock.localScale = Vector3.one * Mathf.Lerp(startScale, scale, left);
        }).SetEase(Ease.InOutSine));
        exit.InsertCallback(.345f, main.Reveal);
        exit.InsertCallback(.49f, () => MusicMgr.Instance.PlaySound("ButtonBack", .52f, 1.6f));
        exit.OnComplete(() =>
        {
            targetGroup.alpha = 1;
            backdrop.blocksRaycasts = false;
            main.GetComponent<CanvasGroup>().interactable = true;
            Destroy(gameObject);
        });
    }
}
