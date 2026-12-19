using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;

/// <summary>按成功的对话轮数写日记。待写素材与短期记忆、MemNet 各自独立。</summary>
public sealed class DiaryService
{
    public const int TurnsPerEntry = 8;
    internal delegate IEnumerator Writer(AIConfig config, DiaryRequest request, Action<string> success);

    private readonly AICharacterConfig character;
    private readonly DiaryStore store;
    private readonly DiaryData data;
    private readonly Writer writer;
    private bool finishedEntry;

    public IReadOnlyList<DiaryEntry> Entries => data.entries;
    public int PendingTurns => data.pending.Count;
    public bool IsWriting { get; private set; }
    public bool HasUnsavedChanges { get; private set; }
    public bool CanWrite => !IsWriting && PendingTurns >= TurnsPerEntry;
    public string SavePath => store.FilePath;
    internal bool ShouldResume => CanWrite && !data.failed;
    public event Action Changed;

    internal static DiaryService Open(AICharacterConfig character)
    {
        if (string.IsNullOrWhiteSpace(character.characterId)) return null;
        var directory = Path.Combine(Application.persistentDataPath, "Diary");
        return new DiaryService(character, new DiaryStore(directory, character.characterId));
    }

    internal DiaryService(AICharacterConfig character, DiaryStore store, Writer writer = null)
    {
        this.character = character;
        this.store = store;
        this.writer = writer ?? LLMApi.WriteDiary;
        data = store.Load(out bool recovered);
        if (recovered) Save();
    }

    /// <summary>只接收有效的玩家原话和中文回复。返回是否应启动后台写作。</summary>
    internal bool AddTurn(string player, string answer, string relationship, DateTime localTime)
    {
        if (string.IsNullOrWhiteSpace(player) || string.IsNullOrWhiteSpace(answer)) return false;
        data.pending.Add(new DiaryTurn
        {
            time = localTime.ToString(DiaryStore.TimeFormat, CultureInfo.InvariantCulture),
            player = Excerpt(player),
            character = Excerpt(answer),
            relationship = relationship
        });
        data.totalTurns++;
        Save();
        // 失败后只在下一批攒满或玩家主动点击重试时重发，避免每句话都触发付费请求。
        return !IsWriting && PendingTurns % TurnsPerEntry == 0;
    }

    private static string Excerpt(string text)
    {
        const int limit = 1500;
        if (text.Length <= limit) return text;
        int end = char.IsHighSurrogate(text[limit - 1]) ? limit - 1 : limit;
        return text.Substring(0, end) + "…";
    }

    internal IEnumerator WritePending(AIConfig config)
    {
        if (!CanWrite || config == null) yield break;
        IsWriting = true;
        try
        {
            Changed?.Invoke();
            while (PendingTurns >= TurnsPerEntry)
            {
                // 拿到有效日记前，八轮素材仍在存档中。新对话只追加到队尾。
                var batch = data.pending.GetRange(0, TurnsPerEntry);
                var request = DiaryWriter.CreateRequest(config, character, batch);
                string result = null;
                yield return writer(config, request, json => result = json);
                string body = DiaryWriter.ReadBody(result);
                if (body == null)
                {
                    // 没收到结果时，底层已提示过本次请求的具体错误。
                    if (result != null) UIError.DiaryInvalid.Show();
                    data.failed = true;
                    Save();
                    yield break;
                }

                data.entries.Add(new DiaryEntry { time = batch[TurnsPerEntry - 1].time, body = body });
                data.pending.RemoveRange(0, TurnsPerEntry);
                data.failed = false;
                finishedEntry = true;
                Save();
                if (PendingTurns >= TurnsPerEntry) Changed?.Invoke();
            }
        }
        finally
        {
            IsWriting = false;
            Changed?.Invoke();
        }
    }

    private void Save()
    {
        HasUnsavedChanges = true;
        SaveIfNeeded();
    }

    internal void SaveIfNeeded()
    {
        if (!HasUnsavedChanges || !store.Save(data, finishedEntry)) return;
        HasUnsavedChanges = false;
        finishedEntry = false;
    }
}
