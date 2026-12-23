using System;
using DG.Tweening;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

/// <summary>编辑当前设备上的 AI 配置。取消只丢弃草稿，保存成功后下一次请求即可使用。</summary>
public sealed class SettingsPanel : TweenPanel
{
    private static readonly string[] Names = { "DeepSeekKey", "MemNetKey", "DashScopeKey", "VoiceId" };
    private readonly InputField[] fields = new InputField[4];
    private readonly Button[] toggles = new Button[3];
    private AIUserSettings initial;
    private Button save;
    private Text status;
    private RectTransform window;
    private CanvasGroup windowGroup, dimmer;
    private bool saved, closing;
    public Action<bool> Closed { get; set; }

    public override void ShowMe()
    {
        if (window != null) return;
        base.ShowMe();
        window = (RectTransform)Layout.Find("Window");
        ClockworkBackdrop.Install(window.Find("Face/Background"), ClockworkBackdrop.Surface.Settings);
        windowGroup = DOTweenMgr.Group(window);
        dimmer = DOTweenMgr.Group(transform.Find("Dimmer"));
        save = GetControl<Button>("SaveButton");
        status = UIAccent.Label(window, "SaveHint", GetControl<Text>("TitleText").font, 25, new Vector2(800, 44));
        status.rectTransform.anchoredPosition = new Vector2(0, -492);
        status.color = new Color32(216, 197, 167, 255);
        AddWeatherCredit();

        bool loaded = AIKeyProvider.TryLoad(out initial);
        string[] values = { initial?.deepSeek, initial?.memNet, initial?.dashScope, initial?.voiceId };
        for (int i = 0; i < fields.Length; i++)
        {
            var input = fields[i] = GetControl<InputField>(Names[i] + "Input");
            var label = input.transform.parent.Find("Label").GetComponent<Text>();
            Image icon = null;
            if (i < toggles.Length)
            {
                toggles[i] = GetControl<Button>(Names[i] + "VisibilityButton");
                icon = input.transform.Find("Icon").GetComponent<Image>();
                SetVisible(i, false);
            }
            input.textComponent.supportRichText = false;
            input.SetTextWithoutNotify(values[i] ?? "");
            input.gameObject.AddComponent<InputFeedback>().Bind(input, icon, label);
            input.onValueChanged.AddListener(_ => RefreshSave());
            input.readOnly = !loaded;
        }
        RefreshSave();
        AnimateOpen();
    }

    private void AddWeatherCredit()
    {
        var credit = UIAccent.Label(window, "WeatherCredit", status.font, 25, new Vector2(640, 74));
        credit.text = "城市由 IP 估算  ·  天气数据 Open-Meteo";
        credit.color = new Color32(234, 217, 185, 216);
        credit.rectTransform.anchoredPosition = new Vector2(0, -844);
        credit.raycastTarget = true;
        var link = credit.gameObject.AddComponent<Button>();
        link.targetGraphic = credit;
        link.onClick.AddListener(() => Application.OpenURL("https://open-meteo.com/"));
    }

    private void AnimateOpen()
    {
        var seq = BeginTransition();
        seq.Insert(0, dimmer.DOFade(1, .165f).From(0));
        seq.Insert(.008f, windowGroup.DOFade(1, .128f).From(0));
        seq.Insert(0, window.DOScale(1, .254f).From(.954f).SetEase(Ease.OutCubic));
        seq.Insert(0, window.DOAnchorPos(window.anchoredPosition, .254f)
            .From(window.anchoredPosition + Vector2.down * 40).SetEase(Ease.OutCubic));
        var emblem = (RectTransform)window.Find("Header/Emblem");
        seq.Insert(.064f, emblem.DOScaleY(1, .28f).From(.76f).SetEase(Ease.OutBack));
        seq.Insert(.064f, emblem.DOAnchorPos(emblem.anchoredPosition, .28f)
            .From(emblem.anchoredPosition + Vector2.up * 23).SetEase(Ease.OutBack));
        seq.Insert(.064f, emblem.Find("Icon").DOLocalRotate(Vector3.zero, .24f).From(Vector3.forward * 39));
        Motion.Enter(seq, window.Find("Header/TitleText"), .041f, Vector2.left * 14, .188f);
        foreach (RectTransform child in window)
            if (child.name == "Brass" || child.name == "Inset")
                seq.Insert(child.anchoredPosition.y > 0 ? .061f : .184f,
                    child.DOScaleX(1, .21f).From(0).SetEase(Ease.OutCubic));
        for (int i = 0; i < fields.Length; i++)
            Motion.Enter(seq, fields[i].transform.parent, .052f + i * .033f, Vector2.down * 18, .186f);
        Motion.Enter(seq, status.transform, .18f, Vector2.down * 10, .17f);
        Motion.Enter(seq, window.Find("Actions"), .183f, Vector2.down * 14, .176f);
    }

    private void RefreshSave()
    {
        if (initial == null)
        {
            status.text = UIError.SettingsUnavailable.Message();
            status.color = new Color32(255, 151, 117, 255);
            UIError.SettingsUnavailable.Show();
            save.interactable = false;
            return;
        }
        save.interactable = fields[0].text.Trim() != initial.deepSeek ||
            fields[1].text.Trim() != initial.memNet || fields[2].text.Trim() != initial.dashScope ||
            fields[3].text.Trim() != initial.voiceId;
        status.text = save.interactable ? "仅保存在本机，清空后保存可移除已填的值" : "";
        status.color = new Color32(216, 197, 167, 255);
    }

    protected override void ClickButton(string controlName)
    {
        if (closing) return;
        switch (controlName)
        {
            case "ExitButton":
            case "CancelButton":
                Audio.PlaySound("ButtonBack", .78f, 1.07f);
                UIMgr.Instance.HidePanel<SettingsPanel>();
                break;
            case "SaveButton":
                Save();
                break;
            default:
                for (int i = 0; i < toggles.Length; i++)
                {
                    if (controlName != toggles[i].name) continue;
                    bool visible = fields[i].contentType == InputField.ContentType.Password;
                    SetVisible(i, visible);
                    var padlock = fields[i].transform.Find("Icon");
                    padlock.DOComplete();
                    padlock.DOPunchRotation(Vector3.forward * (visible ? 10 : -10), .27f, 1)
                        .SetUpdate(true).SetLink(gameObject);
                    Audio.PlaySound("ButtonConfirm", .56f, visible ? 1.25f : .95f);
                    break;
                }
                break;
        }
    }

    private void SetVisible(int i, bool visible)
    {
        var input = fields[i];
        input.contentType = visible ? InputField.ContentType.Standard : InputField.ContentType.Password;
        input.ForceLabelUpdate();
        toggles[i].GetComponentInChildren<Text>().text = visible ? "隐藏" : "显示";
    }

    private void OnApplicationFocus(bool focused)
    {
        if (!focused) MaskKeys();
    }

    private void OnApplicationPause(bool paused)
    {
        if (paused) MaskKeys();
    }

    private void MaskKeys()
    {
        for (int i = 0; i < toggles.Length; i++)
            if (toggles[i] != null) SetVisible(i, false);
    }

    private void Save()
    {
        if (!save.interactable || initial == null) return;
        var data = new AIUserSettings
        {
            deepSeek = fields[0].text.Trim(),
            memNet = fields[1].text.Trim(),
            dashScope = fields[2].text.Trim(),
            voiceId = fields[3].text.Trim()
        };
        foreach (string key in new[] { data.deepSeek, data.memNet, data.dashScope })
            foreach (char c in key)
                if (char.IsWhiteSpace(c) || char.IsControl(c))
                {
                    UIError.InvalidKey.Show();
                    return;
                }
        if (!AIKeyProvider.TrySave(data))
        {
            UIError.SettingsSaveFailed.Show();
            return;
        }
        if (data.memNet != initial.memNet) AIMgr.Instance.Character?.ReloadMemory();
        saved = true;
        Audio.PlaySound("ButtonConfirm", .91f);
        UIMgr.Instance.HidePanel<SettingsPanel>();
    }

    public override void HideMe(UnityAction callback = null)
    {
        if (closing) return;
        closing = true;
        PanelGroup.interactable = false;
        MaskKeys();
        var seq = BeginTransition();
        seq.Join(windowGroup.DOFade(0, .154f));
        seq.Join(window.DOScale(.973f, .149f).SetEase(Ease.InQuad));
        seq.Join(window.DOAnchorPosY(window.anchoredPosition.y - 23, .149f).SetEase(Ease.InQuad));
        seq.Insert(.034f, dimmer.DOFade(0, .165f));
        seq.OnComplete(() =>
        {
            foreach (var input in fields) input.SetTextWithoutNotify("");
            Closed?.Invoke(saved);
            Closed = null;
            base.HideMe(callback);
        });
    }
}
