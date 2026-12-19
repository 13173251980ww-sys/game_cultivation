using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

/// <summary>按落笔顺序翻阅日记。正文超出当前纸面时，按实际排版的完整行续页。</summary>
public sealed class DiaryPanel : BasePanel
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

    public override void ShowMe()
    {
        base.ShowMe();
        dateText = GetControl<Text>("DateText");
        bodyText = GetControl<Text>("DiaryText");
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
        Play(openSound);
    }

    public override void HideMe(UnityAction callback = null)
    {
        Unbind();
        Play(closeSound);
        base.HideMe(callback);
    }

    private void OnDestroy() => Unbind();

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
                diary.SaveIfNeeded();
                if (diary.CanWrite && !diary.HasUnsavedChanges)
                    manager.StartCoroutine(diary.WritePending(manager.Config));
                Refresh();
                break;
        }
    }

    private void TurnTo(int page)
    {
        if (page < 0 || page >= pages.Count || current == page) return;
        Play(page > current ? nextSound : previousSound);
        current = page;
        Render();
    }

    private static void Play(AudioClip clip)
    {
        var camera = Camera.main;
        if (clip != null && camera != null)
            AudioSource.PlayClipAtPoint(clip, camera.transform.position, MusicMgr.Instance.SoundValue);
    }
}
