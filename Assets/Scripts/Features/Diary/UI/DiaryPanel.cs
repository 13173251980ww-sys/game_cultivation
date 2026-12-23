using System;
using System.Collections.Generic;
using System.Globalization;
using DG.Tweening;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

/// <summary>按落笔顺序翻阅日记。正文超出当前纸面时，按实际排版的完整行续页。</summary>
public sealed class DiaryPanel : TweenPanel
{
    [SerializeField] private Text timeText;
    [SerializeField] private Text statusText;
    [SerializeField] private Button retryButton;
    [SerializeField] private Button bookmark;
    [SerializeField] private AudioClip openSound, closeSound, previousSound, nextSound;

    private readonly List<(int entry, string body)> pages = new List<(int, string)>();
    private AIMgr manager;
    private DiaryService diary;
    private Text dateText, bodyText, pageText;
    private Button previous, next;
    private Vector2 paperSize;
    private int current;
    private int latest;
    private RectTransform paper;
    private PageFold fold;
    private DiarySketch sketch;
    private Sequence turn;

    public override void ShowMe()
    {
        base.ShowMe();
        ClockworkBackdrop.Install(Layout.Find("Background"), ClockworkBackdrop.Surface.Page);
        dateText = GetControl<Text>("DateText");
        bodyText = GetControl<Text>("DiaryText");
        if (sketch == null) sketch = DiarySketch.Install(bodyText);
        pageText = GetControl<Text>("PageNumber");
        previous = GetControl<Button>("PreviousPageButton");
        next = GetControl<Button>("NextPageButton");
        pageText.resizeTextForBestFit = true;
        pageText.resizeTextMinSize = 22;
        pageText.resizeTextMaxSize = pageText.fontSize;
        manager = AIMgr.Instance;
        manager.CharacterUpdated -= Bind;
        manager.CharacterUpdated += Bind;
        Bind();
        paper = (RectTransform)Layout.Find("DiaryPage");
        OpenBook();
    }

    private void OpenBook()
    {
        var seq = EnterPage("DiaryTitle");
        seq.InsertCallback(0, () => Audio.PlaySound(openSound, .82f, 1.34f));
        Motion.Enter(seq, paper, 0, new Vector2(-17, -30), .27f);
        seq.Insert(0, paper.DOScaleX(1, .27f).From(.94f).SetEase(Ease.OutCubic));
        Motion.Enter(seq, dateText.transform, .045f, Vector2.down * 10);
        Motion.Enter(seq, bodyText.transform, .115f, Vector2.down * 17);
        Motion.Enter(seq, pageText.transform.parent, .15f, Vector2.down * 12);
        Motion.Enter(seq, statusText.transform, .11f, Vector2.left * 12);
        Motion.Enter(seq, bookmark.transform, .045f, Vector2.up * 33);
        Motion.Enter(seq, paper.Find("JournalIcon"), .045f, Vector2.up * 33);
    }

    public override void HideMe(UnityAction callback = null)
    {
        Unbind();
        turn?.Kill();
        Audio.PlaySound(closeSound, .78f, 1.42f);
        LeavePage(paper, callback);
    }

    protected override void OnDestroy()
    {
        Unbind();
        base.OnDestroy();
    }

    private void Unbind()
    {
        if (manager != null) manager.CharacterUpdated -= Bind;
        if (diary != null) diary.Changed -= Refresh;
        diary = null;
    }

    private void Bind()
    {
        var book = manager.Character?.Diary;
        if (diary != book)
        {
            if (diary != null) diary.Changed -= Refresh;
            diary = book;
            if (diary != null) diary.Changed += Refresh;
            pages.Clear();
            current = latest = 0;
        }
        Refresh();
    }

    private void LateUpdate()
    {
        if (bodyText != null && bodyText.rectTransform.rect.size != paperSize) Refresh();
    }

    private void Refresh()
    {
        // 分辨率改变时重新排版，用户翻看旧日记时保留阅读位置。
        var size = bodyText.rectTransform.rect.size;
        if (size.x <= 0 || size.y <= 0) return;
        bool followLatest = pages.Count == 0 || pages[current].entry == pages[latest].entry;
        int reading = pages.Count == 0 ? 0 : pages[current].entry;
        if (size != paperSize)
        {
            paperSize = size;
            pages.Clear();
            current = latest = 0;
        }
        int start = pages.Count == 0 ? 0 : pages[latest].entry + 1;
        if (diary != null && start < diary.Entries.Count)
        {
            using var layout = new TextGenerator();
            for (int i = start; i < diary.Entries.Count; i++)
            {
                latest = pages.Count;
                if (i == reading || followLatest) current = latest;
                AddPages(layout, i, diary.Entries[i].body);
            }
        }
        Render();
    }

    private void AddPages(TextGenerator layout, int entry, string body)
    {
        var settings = bodyText.GetGenerationSettings(paperSize);
        settings.verticalOverflow = VerticalWrapMode.Overflow;
        float one = layout.GetPreferredHeight("字", settings);
        float step = layout.GetPreferredHeight("字\n字", settings) - one;
        int rows = Mathf.Max(1, 1 + Mathf.FloorToInt((paperSize.y * bodyText.pixelsPerUnit - one) / Mathf.Max(1, step)));
        layout.Populate(body, settings);
        var lines = layout.lines;
        int start = 0;
        for (int line = rows; line < lines.Count; line += rows)
        {
            int end = lines[line].startCharIdx;
            if (end <= start || end >= body.Length) continue;
            var page = body.Substring(start, end - start).Trim();
            if (page.Length > 0) pages.Add((entry, page));
            start = end;
        }
        string tail = body.Substring(start).Trim();
        if (tail.Length > 0) pages.Add((entry, tail));
    }

    private void Render()
    {
        bool empty = pages.Count == 0;
        bool retry = diary != null && (diary.CanWrite || diary.HasUnsavedChanges);
        retryButton.gameObject.SetActive(retry);
        retryButton.interactable = retry && !diary.IsWriting;
        statusText.text = Status();
        if (empty)
        {
            dateText.text = DateTime.Now.ToString("yyyy.MM.dd", CultureInfo.InvariantCulture);
            timeText.text = "";
            bodyText.text = EmptyMessage();
            pageText.text = "00 / 00";
        }
        else
        {
            var page = pages[current];
            var entry = diary.Entries[page.entry];
            dateText.text = entry.time.Substring(0, 10).Replace('-', '.');
            timeText.text = entry.time.Substring(11);
            bodyText.text = page.body;
            pageText.text = $"{current + 1:00} / {pages.Count:00}";
        }
        SetAvailable(previous, current > 0);
        SetAvailable(next, current + 1 < pages.Count);
        // 只在一篇日记的末页留一枚插画，不干扰分页或空白提示。
        bool last = !empty && (current + 1 == pages.Count || pages[current].entry != pages[current + 1].entry);
        sketch.Show(bodyText, last ? diary.Entries[pages[current].entry].time : null);
        bookmark.interactable = current != latest;
    }

    private string Status()
    {
        if (diary == null) return "";
        if (diary.HasUnsavedChanges) return "尚未保存";
        if (diary.IsWriting) return "正在写日记…";
        if (diary.CanWrite) return "日记生成失败";
        string progress = diary.Entries.Count == 0 ? "第一篇" : "下一篇";
        return $"{progress}  {diary.PendingTurns} / {DiaryService.TurnsPerEntry} 轮";
    }

    private string EmptyMessage()
    {
        if (diary == null) return "暂时无法打开日记，请检查角色配置。";
        if (diary.IsWriting) return $"{manager.Character.Config.characterName}正在写第一篇日记。\n\n你可以先回去聊天，稍后再来看。";
        if (diary.CanWrite) return "这篇还没写完。\n\n对话已保留，点上方的「重试」就能继续。";
        int remaining = DiaryService.TurnsPerEntry - diary.PendingTurns;
        return $"还没有日记。\n\n再和{manager.Character.Config.characterName}聊 {remaining} 轮，\n就能读到第一篇日记。";
    }

    private static void SetAvailable(Button button, bool enabled)
    {
        button.interactable = enabled;
        if (!button.TryGetComponent<CanvasGroup>(out var group))
            group = button.gameObject.AddComponent<CanvasGroup>();
        group.alpha = enabled ? 1f : 0.38f;
    }

    protected override void ClickButton(string controlName)
    {
        if (!PanelGroup.interactable) return;
        switch (controlName)
        {
            case "ExitButton":
                UIMgr.Instance.Navigate<DiaryPanel, MainPanel>(this, E_UILayer.Bottom);
                break;
            case "PreviousPageButton": TurnTo(current - 1); break;
            case "NextPageButton": TurnTo(current + 1); break;
            case "Bookmark": TurnTo(latest); break;
            case "RetryDiaryButton":
                if (diary == null || diary.IsWriting) return;
                Audio.PlaySound("ButtonConfirm", .72f);
                diary.SaveIfNeeded();
                if (diary.CanWrite && !diary.HasUnsavedChanges)
                    manager.StartCoroutine(diary.WritePending(manager.Config));
                Refresh();
                break;
        }
    }

    private void TurnTo(int page)
    {
        if (turn != null || page < 0 || page >= pages.Count || current == page) return;
        int direction = page > current ? 1 : -1;
        Audio.PlaySound(direction > 0 ? nextSound : previousSound, .86f, 1.34f);
        if (fold == null) fold = PageFold.Create(paper);
        float edge = direction * (paper.rect.width - fold.rectTransform.rect.width - 72) / 2;
        fold.rectTransform.anchoredPosition = new Vector2(edge, 0);
        fold.enabled = true;
        var date = DOTweenMgr.Group(dateText);
        var body = DOTweenMgr.Group(bodyText);
        var number = DOTweenMgr.Group(pageText);
        var textRect = bodyText.rectTransform;
        Vector2 home = textRect.anchoredPosition;
        turn = Motion.Timeline(this);
        turn.Append(body.DOFade(0, .145f)).Join(date.DOFade(0, .145f))
            .Join(number.DOFade(0, .145f))
            .Join(textRect.DOAnchorPosX(home.x - 47 * direction, .145f).SetEase(Ease.InQuad))
            .AppendCallback(() =>
            {
                // 翻页期间可能发生重新排版或收到新日记。
                current = Mathf.Clamp(page, 0, Mathf.Max(0, pages.Count - 1));
                Render();
                textRect.anchoredPosition = home + Vector2.right * (35 * direction);
            })
            .Append(body.DOFade(1, .18f)).Join(date.DOFade(1, .18f)).Join(number.DOFade(1, .18f))
            .Join(textRect.DOAnchorPos(home, .18f).SetEase(Ease.OutCubic));
        turn.Insert(0, fold.rectTransform.DOAnchorPosX(-edge, .33f).SetEase(Ease.InOutSine));
        turn.Insert(0, fold.DOFade(1, .14f).From(0));
        turn.Insert(.16f, fold.DOFade(0, .17f));
        turn.OnKill(() =>
        {
            turn = null;
            if (fold == null || body == null) return;
            fold.enabled = false;
            textRect.anchoredPosition = home;
            body.alpha = date.alpha = number.alpha = 1;
        });
    }
}
