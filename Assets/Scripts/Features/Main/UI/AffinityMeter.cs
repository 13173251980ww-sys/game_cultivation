using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

/// <summary>仅读取角色已经结算的实际值。切回主界面时立即校准，不重复播放奖励。</summary>
public sealed class AffinityMeter : MonoBehaviour
{
    [SerializeField] private Slider bar;
    [SerializeField] private Text valueText;
    private AIMgr manager;
    private AffectionService source;
    private RectTransform heart;
    private Text deltaText;
    private Sequence change;
    private int target;
    private AffectionLevel unlocked;

    public static string Summary(AffectionService affection)
    {
        if (affection.Value >= affection.MaxValue) return "好感度已满";
        string today = $"今日好感 +{affection.TodayGain}/{affection.DailyLimit}";
        if (affection.TodayGain >= affection.DailyLimit) return today + "  ·  已达上限";
        string delta = affection.LastDelta == 0 ? "" : $" {affection.LastDelta:+0;-0}";
        return $"{today}  ·  {affection.LastReason}{delta}";
    }

    private void Awake()
    {
        heart = (RectTransform)transform.Find("Heart");
        deltaText = UIAccent.Label(transform, "AffinityDelta", valueText.font, 48, new Vector2(160, 68));
        deltaText.enabled = false;
        valueText.resizeTextMaxSize = valueText.fontSize;
        valueText.resizeTextMinSize = 26;
        valueText.resizeTextForBestFit = true;
    }

    private void OnEnable()
    {
        manager = AIMgr.Instance;
        manager.CharacterUpdated += Refresh;
        Refresh();
    }

    private void OnDisable()
    {
        if (manager != null) manager.CharacterUpdated -= Refresh;
        source = null;
        change?.Kill();
        if (heart != null) heart.localScale = Vector3.one;
        if (deltaText != null) deltaText.enabled = false;
    }

    private void Refresh()
    {
        var affection = manager.Character?.Affection;
        int value = affection?.Value ?? 0;
        bar.maxValue = affection?.MaxValue ?? 100;
        if (source == null || source != affection)
        {
            change?.Kill();
            source = affection;
            unlocked = affection?.UnlockedLevel ?? AffectionLevel.Stranger;
            target = value;
            bar.SetValueWithoutNotify(value);
            valueText.text = affection == null ? "--" : value.ToString();
            return;
        }
        int delta = value - target;
        if (delta == 0) return;
        if (delta > 0) GetComponentInParent<MainPanel>()?.Accents?.Affinity();
        target = value;
        bool newOutfit = affection.UnlockedLevel > unlocked;
        unlocked = affection.UnlockedLevel;
        change?.Kill();
        heart.localScale = Vector3.one;
        deltaText.enabled = true;
        deltaText.text = delta.ToString("+0;-0");
        deltaText.color = delta > 0 ? UIAccent.Gold : new Color32(255, 144, 125, 255);
        deltaText.rectTransform.anchoredPosition = new Vector2(91, -142);
        change = DOTweenMgr.Instance.Timeline(this);
        change.AppendInterval(.12f);
        if (delta > 0)
            change.AppendCallback(() => MusicMgr.Instance.PlaySound(newOutfit ? "Unlock" : "AffinityUp", 1.2f));
        change.Append(DOVirtual.Float(bar.value, value, .46f, v =>
        {
            bar.SetValueWithoutNotify(v);
            valueText.text = Mathf.RoundToInt(v).ToString();
        }).SetEase(Ease.InOutSine));
        change.Join(heart.DOPunchScale(Vector3.one * .23f, .38f, 2, .5f));
        change.Join(deltaText.DOFade(1, .11f).From(0));
        change.Join(deltaText.rectTransform.DOAnchorPosY(-101, .75f).SetEase(Ease.OutCubic));
        change.Append(deltaText.DOFade(0, .27f));
        if (newOutfit)
            change.AppendCallback(() => UIMgr.Instance.GetPanel<MainPanel>()?.ShowUnlock(unlocked));
        change.OnKill(() =>
        {
            change = null;
            if (deltaText != null) deltaText.enabled = false;
            if (heart != null) heart.localScale = Vector3.one;
        });
    }
}
