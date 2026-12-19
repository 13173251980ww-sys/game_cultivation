using UnityEngine;
using UnityEngine.UI;

/// <summary>发送一条消息，展示最新回复。好感度只在 AIChatService 中结算。</summary>
public sealed class MainChatBar : MonoBehaviour
{
    [SerializeField] private InputField input;
    [SerializeField] private Button send;
    [SerializeField] private RectTransform replyPanel;
    [SerializeField] private Text title;
    [SerializeField] private Text content;
    [SerializeField] private ScrollRect scroll;
    [SerializeField] private Button close;

    private void Awake()
    {
        send.onClick.AddListener(Send);
        input.onSubmit.AddListener(_ => Send());
        close.onClick.AddListener(() => replyPanel.gameObject.SetActive(false));
    }

    private void Send()
    {
        string message = input.text.Trim();
        if (message.Length == 0 || !send.interactable) return;

        var manager = AIMgr.Instance;
        if (manager.IsWaitingForReply) return;

        SetWaiting(true);
        ShowReply(manager.Character?.Config.characterName, "正在回复…");
        manager.Chat(message, reply =>
        {
            if (this == null) return;
            SetWaiting(false);
            input.SetTextWithoutNotify(string.Empty);
            var character = manager.Character;
            var affection = character.Affection;
            string heading = character.Config.characterName;
            if (affection != null)
            {
                heading += "  ·  " + affection.LevelName;
                if (affection.LastDelta != 0)
                    heading += $"     好感度 {affection.LastDelta:+0;-0}";
            }
            ShowReply(heading, reply);
        }, error =>
        {
            if (this == null) return;
            SetWaiting(false);
            // 不把 HTTP 响应体或其他调试信息显示给玩家，保留原输入方便重试。
            string hint = error == "DeepSeek API Key 未配置"
                ? "请配置 DeepSeek 密钥后重试。"
                : "暂时无法回复，请稍后重试。";
            ShowReply("发送失败", hint);
        });
    }

    private void SetWaiting(bool waiting)
    {
        send.interactable = !waiting;
        input.readOnly = waiting;
    }

    private void ShowReply(string heading, string text)
    {
        title.text = heading;
        content.text = text;
        replyPanel.gameObject.SetActive(true);
        scroll.StopMovement();
        content.rectTransform.anchoredPosition = Vector2.zero;
        ResizeReply();
    }

    private void OnEnable() => ResizeReply();

    private void OnRectTransformDimensionsChange() => ResizeReply();

    private void ResizeReply()
    {
        if (replyPanel == null || !replyPanel.gameObject.activeInHierarchy) return;
        float height = Mathf.Ceil(content.preferredHeight);
        // 用正文的实际排版高度截取整行，避免长回复初次展开时露出半行字。
        const int visibleLines = 5;
        int lines = content.cachedTextGeneratorForLayout.lineCount;
        float visibleHeight = lines > visibleLines ? Mathf.Ceil(height * visibleLines / lines) : height;
        content.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height);
        // 上下留给标题与装饰边框，较长的回复可以滚动阅读。
        float padding = -scroll.GetComponent<RectTransform>().sizeDelta.y;
        replyPanel.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, Mathf.Clamp(visibleHeight + padding, 202, 480));
    }
}
