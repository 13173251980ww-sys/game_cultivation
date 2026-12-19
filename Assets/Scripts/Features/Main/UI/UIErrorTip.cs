using System.Collections;
using System.Collections.Generic;
using Cultivation.UI;
using UnityEngine;

/// <summary>同一个系统层提示承接所有界面的错误。初始化期间的错误先排队，不拦截点击。</summary>
public sealed class UIErrorTip : MonoBehaviour
{
    private static readonly Queue<UIError> pending = new Queue<UIError>();
    private static UIErrorTip instance;
    private UINotice tip;
    private MainPanel home;
    private RectTransform root;
    private float top = 40;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetQueue()
    {
        instance = null;
        pending.Clear();
    }

    internal static UIErrorTip Install(MainPanel main)
    {
        if (instance != null) return instance;
        var rect = (RectTransform)new GameObject("ErrorTip", typeof(RectTransform)).transform;
        rect.SetParent(UIMgr.Instance.GetLayerFather(E_UILayer.System), false);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.sizeDelta = Vector2.zero;
        rect.gameObject.AddComponent<PanelLayout>();
        instance = rect.gameObject.AddComponent<UIErrorTip>();
        instance.root = rect;
        instance.home = main;
        if (Application.isMobilePlatform && Screen.safeArea.height > 0)
            instance.top = Mathf.Max(40, (Screen.height - Screen.safeArea.yMax) * rect.rect.height / Screen.height + 12);
        instance.tip = main.CreateNotice(rect, new Vector2(.5f, 1), Vector2.zero);
        if (pending.Count > 0) instance.StartCoroutine(instance.Display());
        return instance;
    }

    internal static void Post(UIError error)
    {
        if (!Application.isPlaying || pending.Contains(error)) return;
        pending.Enqueue(error);
        if (instance != null && pending.Count == 1) instance.StartCoroutine(instance.Display());
    }

    private IEnumerator Display()
    {
        while (pending.Count > 0)
        {
            transform.SetAsLastSibling();
            tip.Show(pending.Peek().Message(), null, 2.35f);
            MusicMgr.Instance.PlaySound("ButtonDenied", .76f);
            while (tip.IsVisible && home != null)
            {
                // 避开主界面的时钟和聊天气泡。打开设置时使用窗口上方的留白。
                bool settings = UIMgr.Instance.GetPanel<SettingsPanel>() != null;
                Vector2 position = settings ? Vector2.down * top :
                    home.isActiveAndEnabled ? home.ErrorPosition : Vector2.down * (top + 174);
                root.anchoredPosition = position * root.localScale.x;
                yield return null;
            }
            pending.Dequeue();
        }
    }

    private void OnDestroy()
    {
        if (instance == this) instance = null;
    }
}
