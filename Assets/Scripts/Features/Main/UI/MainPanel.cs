using System.Collections.Generic;
using System.Linq;
using DG.Tweening;
using Live2D.Cubism.Core;
using Live2D.Cubism.Framework.MotionFade;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.Events;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.UI;

public sealed class MainPanel : TweenPanel
{
    [SerializeField] private Live2DGraphic duskBackground;
    [SerializeField] private Live2DGraphic nightBackground;
    [SerializeField] private Live2DGraphic character;
    private Tween roomFade;
    private bool? night;
    private AsyncOperationHandle<IList<Object>> outfitAssets;
    private TimeWeatherDisplay timeWeather;
    private Transform gear;
    private MainChatBar chat;
    private UIErrorTip errorTip;
    private Vector2 belowClock;
    private UINotice notice, upperNotice;
    public Vector2 ErrorPosition => belowClock + Vector2.down * (upperNotice.IsVisible ? 122 : 0);
    private string changedOutfit;
    private int outfitRequest;
    private bool restoringOutfit;
    private bool quitting;
    private static string OutfitPreference => "CurrentOutfit." + AIMgr.Instance.Character?.Config.characterId;
    public string CurrentOutfit { get; private set; } = OutfitRules.Default;
    public MainAccents Accents { get; private set; }

    public RectTransform Clock => (RectTransform)timeWeather.transform.Find("TubeClock");
    public bool FirstFrameReady => night.HasValue && !restoringOutfit && character.HasFrame &&
        (night == true ? nightBackground : duskBackground).HasFrame;

    public override void ShowMe()
    {
        bool first = Layout == null;
        if (!first && gameObject.activeSelf && PanelGroup.interactable) return;
        gameObject.SetActive(true);
        base.ShowMe();
        if (first)
        {
            timeWeather = Layout.Find("TimeWeather").gameObject.AddComponent<TimeWeatherDisplay>();
            gear = Layout.Find("SettingsButton/Icon");
            chat = Layout.Find("ChatBar").GetComponent<MainChatBar>();
            RoomAtmosphere.Install(character, nightBackground);
            Accents = MainAccents.Install(Layout);
            notice = CreateNotice(Layout, new Vector2(.5f, 0),
                new Vector2(0, ((RectTransform)chat.transform).anchoredPosition.y + 187));
            var clock = (RectTransform)timeWeather.transform;
            belowClock = new Vector2(-42, clock.anchoredPosition.y - clock.rect.height - 16);
            upperNotice = CreateNotice(Layout, new Vector2(.5f, 1), belowClock);
            errorTip = UIErrorTip.Install(this);
            Audio.PlayBKMusic("MainDusk");
            Audio.PlayAmbience("MainRoom");
            Audio.PreloadSounds("ButtonConfirm", "ButtonBack", "ButtonDenied", "ChatSend",
                "ChatReceive", "WardrobeChange", "AffinityUp", "Unlock");
            string saved = PlayerPrefs.GetString(OutfitPreference, OutfitRules.Default);
            if (saved != CurrentOutfit && OutfitRules.CanWear(saved, AIMgr.Instance.Character?.Affection))
            {
                restoringOutfit = true;
                ChangeOutfit(saved, changed =>
                {
                    if (this == null || quitting) return;
                    restoringOutfit = false;
                    if (!changed) UIError.OutfitLoadFailed.Show();
                });
            }
        }
        Audio.ResumeBKMusic();
        var seq = BeginTransition();
        float delay = first ? .04f : .015f;
        // 首次显示由开场时钟对位。日记和衣柜返回时仍保留原来的下滑。
        Motion.Enter(seq, timeWeather.transform, first ? .2f : 0, first ? Vector2.zero : Vector2.up * 34);
        Motion.Enter(seq, Layout.Find("AffinityMeter"), delay, Vector2.up * 32);
        Motion.Enter(seq, gear.parent, delay * 1.7f, Vector2.up * 30);
        Motion.Enter(seq, Layout.Find("BattleButton"), delay * 2, Vector2.right * 48);
        Motion.Enter(seq, Layout.Find("DiaryButton"), delay * 3, Vector2.right * 48);
        Motion.Enter(seq, Layout.Find("WardrobeButton"), delay * 4, Vector2.right * 48);
        Motion.Enter(seq, Layout.Find("ChatBar"), delay * 4.5f, Vector2.down * 44);
        if (!string.IsNullOrEmpty(changedOutfit))
        {
            string outfit = changedOutfit;
            changedOutfit = null;
            seq.InsertCallback(.055f, Accents.Dress);
            seq.InsertCallback(.21f, () => ShowNotice("已换上" + outfit, "WardrobeButton"));
        }
    }

    public UINotice CreateNotice(Transform parent, Vector2 anchor, Vector2 pos) =>
        new UINotice(parent, Layout.Find("ChatBar").GetComponent<Image>(),
            GetControl<Text>("AffinityLabel").font, anchor, pos);

    public void ShowNotice(string message, string button)
    {
        // 发送中或已有回复时，把提示放在时钟下方，留出完整的对话区。
        var destination = chat.HasReply ? upperNotice : notice;
        destination.Show(message, Layout.Find(button + "/Icon").GetComponent<Image>().sprite);
    }

    public void ShowUnlock(AffectionLevel level)
    {
        if (!isActiveAndEnabled) return;
        upperNotice.Show("达到「" + AffectionService.NameOf(level) + "」，已解锁新服装",
            Layout.Find("WardrobeButton/Icon").GetComponent<Image>().sprite, 2.4f);
    }

    public void OnReply(int length, int delta) => character.React(length, delta);

    public void OutfitSelected(string label)
    {
        changedOutfit = label;
        PlayerPrefs.SetString(OutfitPreference, CurrentOutfit);
        PlayerPrefs.Save();
    }

    public override void HideMe(UnityAction callback = null)
    {
        FinishEntrance();
        // 返回时复用主界面，隐藏期间暂停角色和房间的模型更新。
        gameObject.SetActive(false);
        base.HideMe(callback);
    }

    protected override void ClickButton(string controlName)
    {
        if (!PanelGroup.interactable) return;
        switch (controlName)
        {
            case "AffinityMeter":
                var affection = AIMgr.Instance.Character?.Affection;
                if (affection == null) break;
                Accents.Affinity();
                Audio.PlaySound("ButtonConfirm", .73f);
                upperNotice.Show(AffinityMeter.Summary(affection),
                    Layout.Find("AffinityMeter/Heart").GetComponent<Image>().sprite, 2.8f);
                break;
            case "SettingsButton":
                PanelGroup.interactable = false;
                Audio.PlaySound("ButtonConfirm", .73f);
                gear.DOKill();
                gear.DOLocalRotate(Vector3.back * 45, .245f).SetUpdate(true).SetLink(gameObject);
                UIMgr.Instance.ShowPanel<SettingsPanel>(E_UILayer.Top,
                    panel => panel.Closed = SettingsClosed, () => SettingsClosed(false));
                break;
            case "BattleButton":
                Open<BattlePanel>();
                break;
            case "DiaryButton":
                Open<DiaryPanel>();
                break;
            case "WardrobeButton":
                Open<WardrobePanel>();
                break;
        }
    }

    private void SettingsClosed(bool saved)
    {
        if (this == null) return;
        PanelGroup.interactable = true;
        gear.DOKill();
        gear.DOLocalRotate(Vector3.zero, .215f).SetUpdate(true).SetLink(gameObject);
        if (saved) ShowNotice("设置已保存", "SettingsButton");
    }

    public void ChangeOutfit(string outfit, UnityAction<bool> completed)
    {
        if (!OutfitRules.CanWear(outfit, AIMgr.Instance.Character?.Affection))
        {
            completed?.Invoke(false);
            return;
        }
        int request = ++outfitRequest;
        // 每张卡片的名称对应一个 Addressables 标签。资源由主界面持有，关闭衣柜不影响角色。
        Addressables.LoadAssetsAsync<Object>(outfit, null, false).Completed += handle =>
        {
            var assets = handle.Result;
            bool changed = this != null && request == outfitRequest && handle.Status == AsyncOperationStatus.Succeeded &&
                character.TrySetModel(assets.OfType<CubismMoc>().FirstOrDefault(),
                    assets.OfType<Texture2D>().FirstOrDefault(),
                    assets.OfType<CubismFadeMotionData>().FirstOrDefault());
            if (changed)
            {
                ReleaseOutfit();
                outfitAssets = handle;
                CurrentOutfit = outfit;
            }
            else
            {
                Addressables.Release(handle);
                if (this != null && request == outfitRequest)
                    Debug.LogError($"换装失败，请检查 {outfit} 的模型、贴图和待机动作。");
            }
            completed?.Invoke(changed);
        };
    }

    private void ReleaseOutfit()
    {
        if (outfitAssets.IsValid())
            Addressables.Release(outfitAssets);
    }

    private void OnApplicationQuit() => quitting = true;

    protected override void OnDestroy()
    {
        base.OnDestroy();
        if (quitting) return;
        if (errorTip != null) Destroy(errorTip.gameObject);
        ReleaseOutfit();
        Audio.StopBKMusic();
        Audio.ReleaseSounds();
    }

    public void SyncRoom(int hour, bool immediate)
    {
        bool toNight = hour < 7 || hour >= 19;
        if (night == toNight && (!immediate || roomFade == null)) return;
        roomFade?.Kill();
        night = toNight;
        float alpha = toNight ? 1 : 0;
        if (immediate)
        {
            // 启动和从其他面板返回时，第一帧就使用当前时段，避免先闪出另一套房间。
            nightBackground.color = new Color(1, 1, 1, alpha);
            duskBackground.gameObject.SetActive(!toNight);
            nightBackground.gameObject.SetActive(toNight);
            return;
        }

        // 只有过渡期间两套房间同时更新。淡出夜景时，底下的夕照始终不透明。
        duskBackground.gameObject.SetActive(true);
        nightBackground.gameObject.SetActive(true);
        roomFade = nightBackground.DOFade(alpha, .55f)
            .SetEase(Ease.InOutSine).SetUpdate(true).SetLink(gameObject)
            .OnComplete(() => (toNight ? duskBackground : nightBackground).gameObject.SetActive(false))
            .OnKill(() => roomFade = null);
    }

    protected override void OnDisable()
    {
        roomFade?.Complete();
        notice?.Hide();
        upperNotice?.Hide();
        base.OnDisable();
    }

    private void Open<T>() where T : BasePanel
    {
        PanelGroup.interactable = false;
        Audio.PlaySound("ButtonConfirm", .76f);
        var ui = UIMgr.Instance;
        ui.ShowPanel<LoadingPanel>(E_UILayer.System,
            loading => loading.OpenFromMain<T>(this),
            () =>
            {
                // 加载页资源不可用时仍允许原来的跳转。
                PanelGroup.interactable = true;
                ui.Navigate<MainPanel, T>(this, E_UILayer.Middle, keepCurrent: true);
            });
    }
}
