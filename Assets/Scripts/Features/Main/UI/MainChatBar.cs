using DG.Tweening;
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
    private UINotice bubble;
    private Image mail;
    private Sequence replyMotion, sending;
    private Vector2 replyOrigin;
    private string deferredTitle, deferredText;
    private AIMgr manager;
    public bool HasReply => input.readOnly || replyPanel.gameObject.activeSelf || bubble.IsVisible;

    private void Awake()
    {
        send.onClick.AddListener(Send);
        input.onSubmit.AddListener(_ => Send());
        close.onClick.AddListener(CloseReply);
        mail = transform.Find("MailIcon").GetComponent<Image>();
        mail.color = UIAccent.Cream;
        input.gameObject.AddComponent<InputFeedback>().Bind(input, mail);
        content.supportRichText = false;
        replyOrigin = replyPanel.anchoredPosition;
        bubble = new UINotice(transform, GetComponent<Image>(), content.font,
            new Vector2(0, 1), new Vector2(0, 171));
        manager = AIMgr.Instance;
        manager.WaitingChanged += SetWaiting;
        SetWaiting(manager.IsWaitingForReply);
    }

    private void OnDestroy()
    {
        if (manager != null) manager.WaitingChanged -= SetWaiting;
    }

    private void Send()
    {
        if (!send.IsInteractable()) return;
        manager.Chat(input.text.Trim(), reply =>
        {
            if (this == null) return;
            input.SetTextWithoutNotify(string.Empty);
            var character = manager.Character;
            var affection = character.Affection;
            string heading = character.Config.characterName;
            if (affection != null)
            {
                heading += "  ·  " + affection.LevelName;
                heading += $"     {affection.LastReason}";
                if (affection.LastDelta != 0)
                    heading += $"  好感度 {affection.LastDelta:+0;-0}";
            }
            Present(heading, reply);
        });
    }

    private void SetWaiting(bool waiting)
    {
        send.interactable = !waiting;
        input.readOnly = waiting;
        if (waiting && isActiveAndEnabled) SendFeedback();
        else if (!waiting)
        {
            sending?.Kill();
            bubble.Hide();
        }
    }

    private void SendFeedback()
    {
        sending?.Kill();
        replyMotion?.Kill();
        replyPanel.gameObject.SetActive(false);
        bubble.Hide();
        MusicMgr.Instance.PlaySound("ChatSend", 1.15f);
        GetComponentInParent<MainPanel>()?.Accents?.Send((RectTransform)send.transform, mail.rectTransform);
        var plane = (RectTransform)send.transform.Find("Icon");
        var origin = plane.anchoredPosition;
        var tint = input.textComponent.color;
        sending = DOTweenMgr.Instance.Timeline(this);
        sending.Append(plane.DOAnchorPos(origin + new Vector2(23, 20), .125f).SetEase(Ease.InQuad))
            .Join(plane.GetComponent<Image>().DOFade(0, .125f))
            .Join(input.textComponent.DOFade(.24f, .125f))
            .Append(plane.DOAnchorPos(origin, .125f).From(origin - new Vector2(16, 14), false))
            .Join(plane.GetComponent<Image>().DOFade(1, .125f))
            .AppendInterval(.12f)
            .AppendCallback(() => bubble.Show("正在回复…", mail.sprite, 0))
            .OnKill(() =>
            {
                sending = null;
                if (plane == null) return;
                plane.anchoredPosition = origin;
                var image = plane.GetComponent<Image>();
                var color = image.color;
                color.a = 1;
                image.color = color;
                input.textComponent.color = tint;
            });
    }

    private void Present(string heading, string text)
    {
        sending?.Kill();
        if (!isActiveAndEnabled)
        {
            deferredTitle = heading;
            deferredText = text;
            return;
        }
        bubble.Hide();
        MusicMgr.Instance.PlaySound("ChatReceive", 1.14f);
        var main = GetComponentInParent<MainPanel>();
        main?.Accents?.Receive(mail.rectTransform);
        main?.OnReply(text.Length, manager.Character.Affection?.LastDelta ?? 0);
        if (text.Length <= 18 && !text.Contains("\n"))
        {
            bubble.Show(text, mail.sprite, Mathf.Max(1.65f, text.Length * .16f));
            return;
        }
        ShowReply(heading, text);
    }

    private void CloseReply()
    {
        replyMotion?.Kill();
        MusicMgr.Instance.PlaySound("ButtonBack", .68f);
        replyMotion = DOTweenMgr.Instance.Timeline(this);
        replyMotion.Append(DOTweenMgr.Group(replyPanel).DOFade(0, .13f))
            .Join(replyPanel.DOAnchorPos(replyOrigin - Vector2.up * 14, .13f))
            .OnComplete(() => replyPanel.gameObject.SetActive(false))
            .OnKill(() => replyMotion = null);
    }

    private void ShowReply(string heading, string text)
    {
        title.text = heading;
        content.text = text;
        replyPanel.gameObject.SetActive(true);
        scroll.StopMovement();
        content.rectTransform.anchoredPosition = Vector2.zero;
        ResizeReply();
        replyMotion?.Kill();
        replyPanel.anchoredPosition = replyOrigin;
        replyMotion = DOTweenMgr.Instance.Timeline(this);
        DOTweenMgr.Instance.Enter(replyMotion, replyPanel, 0, Vector2.down * 20);
        replyMotion.OnKill(() => replyMotion = null);
    }

    private void OnEnable()
    {
        if (deferredText != null)
        {
            Present(deferredTitle, deferredText);
            deferredTitle = deferredText = null;
        }
        else if (input.readOnly) bubble.Show("正在回复…", mail.sprite, 0);
        else ResizeReply();
    }

    private void OnDisable()
    {
        sending?.Kill();
        replyMotion?.Complete();
        bubble?.Hide();
    }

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
