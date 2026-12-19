using System.Collections.Generic;
using System.Linq;
using DG.Tweening;
using Live2D.Cubism.Core;
using Live2D.Cubism.Framework.MotionFade;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.Events;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.SceneManagement;

public sealed class MainPanel : BasePanel
{
    [SerializeField] private Live2DGraphic duskBackground;
    [SerializeField] private Live2DGraphic nightBackground;
    [SerializeField] private Live2DGraphic character;
    private Tween roomFade;
    private AsyncOperationHandle<IList<Object>> outfitAssets;
    internal string CurrentOutfit { get; private set; } = "Outfit08_LabCoat";

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void OpenOnStartup()
    {
        if (SceneManager.GetActiveScene().name == "MainScene")
            UIMgr.Instance.ShowPanel<MainPanel>(E_UILayer.Bottom);
    }

    public override void ShowMe()
    {
        gameObject.SetActive(true);
        base.ShowMe();
    }

    public override void HideMe(UnityAction callback = null)
    {
        // 返回时复用主界面，隐藏期间暂停角色和房间的模型更新。
        gameObject.SetActive(false);
        base.HideMe(callback);
    }

    protected override void ClickButton(string controlName)
    {
        switch (controlName)
        {
            case "SettingsButton":
                UIMgr.Instance.ShowPanel<SettingsPanel>(E_UILayer.Top);
                break;
            case "TimeWeather":
                ToggleRoom();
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

    internal void ChangeOutfit(string outfit, UnityAction<bool> completed)
    {
        // 每张卡片的名称对应一个 Addressables 标签。资源由主界面持有，关闭衣柜不影响角色。
        Addressables.LoadAssetsAsync<Object>(outfit, null, false).Completed += handle =>
        {
            var assets = handle.Result;
            bool changed = this != null && handle.Status == AsyncOperationStatus.Succeeded &&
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
                if (this != null)
                    Debug.LogError($"换装失败，请检查 {outfit} 的模型、贴图和待机动作。");
            }
            completed(changed);
        };
    }

    private void ReleaseOutfit()
    {
        if (outfitAssets.IsValid())
            Addressables.Release(outfitAssets);
    }

    private void OnDestroy() => ReleaseOutfit();

    private void ToggleRoom()
    {
        if (roomFade != null)
            return;

        // 夜景叠在夕照上方，只淡入淡出上层，避免切换时露出画布底色。
        bool toNight = !nightBackground.gameObject.activeSelf;
        if (toNight)
            nightBackground.color = new Color(1f, 1f, 1f, 0f);

        var incoming = toNight ? nightBackground : duskBackground;
        var outgoing = toNight ? duskBackground : nightBackground;
        incoming.gameObject.SetActive(true);
        roomFade = nightBackground.DOFade(toNight ? 1f : 0f, 0.55f)
            .SetEase(Ease.InOutSine).SetUpdate(true)
            .OnComplete(() =>
            {
                outgoing.gameObject.SetActive(false);
                roomFade = null;
            });
    }

    private void OnDisable() => roomFade?.Complete();

    private void Open<T>() where T : BasePanel
    {
        var group = GetComponent<CanvasGroup>();
        if (!group.interactable)
            return;

        group.interactable = false;
        var ui = UIMgr.Instance;
        ui.ShowPanel<LoadingPanel>(E_UILayer.System,
            loading => loading.OpenFromMain<T>(this),
            () =>
            {
                // 加载页资源不可用时仍允许原来的跳转。
                group.interactable = true;
                ui.Navigate<MainPanel, T>(this, E_UILayer.Middle, keepCurrent: true);
            });
    }
}
