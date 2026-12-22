using Features.Battle;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public sealed class BattlePanel : BasePanel
{
    private const string SceneName = "BattleScene";
    private GameObject mainCamera;
    private Light mainSun;
    private bool standalone;
    private bool navigation;
    private BattleSession session;
    public bool Ready { get; private set; }

    // 在编辑器直接从 BattleScene 播放时也加载同一个 Addressables 面板。
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void StartFromBattle()
    {
        if (SceneManager.GetActiveScene().name != SceneName) return;
        var canvas = new GameObject("Battle Canvas", typeof(Canvas), typeof(GraphicRaycaster));
        canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        if (!EventSystem.current)
            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        UIMgr.Instance.ShowPanel<BattlePanel>(E_UILayer.Middle);
    }

    public override void ShowMe()
    {
        if (Ready) return;
        base.ShowMe();
        standalone = SceneManager.GetActiveScene().name == SceneName;
        if (EventSystem.current)
        {
            navigation = EventSystem.current.sendNavigationEvents;
            EventSystem.current.sendNavigationEvents = false;
        }
        if (standalone) BindSession();
        else EnterBattle();
    }

    private void EnterBattle()
    {
        PanelGroup.interactable = false;
        PanelGroup.blocksRaycasts = false;
        mainCamera = Camera.main ? Camera.main.gameObject : null;
        mainSun = RenderSettings.sun && RenderSettings.sun.enabled ? RenderSettings.sun : null;

        // 加载期间保留主相机，在战斗场景激活的同一帧交接。
        SceneManager.sceneLoaded += OnBattleLoaded;
        SceneManager.LoadSceneAsync(SceneName, LoadSceneMode.Additive);
    }

    private void OnBattleLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.name != SceneName || mode != LoadSceneMode.Additive) return;
        SceneManager.sceneLoaded -= OnBattleLoaded;
        if (mainCamera) mainCamera.SetActive(false);
        if (mainSun) mainSun.enabled = false;
        BindSession();
        PanelGroup.interactable = true;
        PanelGroup.blocksRaycasts = true;
    }

    private void BindSession()
    {
        session = FindObjectOfType<BattleSession>();
        if (!session)
        {
            Debug.LogError("BattleScene 缺少 BattleSession，返回主界面。");
            ExitBattle();
            return;
        }
        session.Bind(transform.Find("Layout"));
        Ready = true;
    }

    protected override void ClickButton(string controlName)
    {
        if (controlName == "ExitButton" && Ready)
            ExitBattle();
    }

    private void ExitBattle()
    {
        Ready = false;
        if (session) session.StopBattle();
        PanelGroup.interactable = false;
        PanelGroup.blocksRaycasts = false;
        if (standalone)
        {
            Instantiate(Resources.Load<OpeningPanel>("UI/OpeningPanel"));
            UIMgr.Instance.HidePanel<BattlePanel>();
            return;
        }

        // 战斗相机随场景卸载，立即恢复主相机，避免等到下一帧。
        SceneManager.sceneUnloaded += OnBattleUnloaded;
        SceneManager.UnloadSceneAsync(SceneName);
    }

    private void OnBattleUnloaded(Scene scene)
    {
        if (scene.name != SceneName) return;
        SceneManager.sceneUnloaded -= OnBattleUnloaded;
        if (mainCamera) mainCamera.SetActive(true);
        if (mainSun) mainSun.enabled = true;
        UIMgr.Instance.ShowPanel<MainPanel>(E_UILayer.Bottom);
        UIMgr.Instance.HidePanel<BattlePanel>();
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnBattleLoaded;
        SceneManager.sceneUnloaded -= OnBattleUnloaded;
        if (EventSystem.current) EventSystem.current.sendNavigationEvents = navigation;
    }
}
