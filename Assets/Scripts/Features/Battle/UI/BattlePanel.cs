using System.Collections;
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
        if (standalone) Ready = true;
        else StartCoroutine(EnterBattle());
    }

    private IEnumerator EnterBattle()
    {
        PanelGroup.interactable = false;
        PanelGroup.blocksRaycasts = false;
        mainCamera = Camera.main ? Camera.main.gameObject : null;
        mainSun = RenderSettings.sun && RenderSettings.sun.enabled ? RenderSettings.sun : null;
        if (mainCamera) mainCamera.SetActive(false);
        if (mainSun) mainSun.enabled = false;

        yield return SceneManager.LoadSceneAsync(SceneName, LoadSceneMode.Additive);
        Ready = true;
        PanelGroup.interactable = true;
        PanelGroup.blocksRaycasts = true;
    }

    protected override void ClickButton(string controlName)
    {
        if (controlName == "ExitButton" && Ready)
            StartCoroutine(ExitBattle());
    }

    private IEnumerator ExitBattle()
    {
        Ready = false;
        PanelGroup.interactable = false;
        PanelGroup.blocksRaycasts = false;
        if (standalone)
        {
            Instantiate(Resources.Load<OpeningPanel>("UI/OpeningPanel"));
            UIMgr.Instance.HidePanel<BattlePanel>();
            yield break;
        }

        yield return SceneManager.UnloadSceneAsync(SceneName);
        if (mainCamera) mainCamera.SetActive(true);
        if (mainSun) mainSun.enabled = true;
        UIMgr.Instance.ShowPanel<MainPanel>(E_UILayer.Bottom);
        UIMgr.Instance.HidePanel<BattlePanel>();
    }

    private void OnDisable()
    {
        if (EventSystem.current) EventSystem.current.sendNavigationEvents = navigation;
    }
}
