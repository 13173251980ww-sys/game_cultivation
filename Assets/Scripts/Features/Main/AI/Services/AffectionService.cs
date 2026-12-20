using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;

/// <summary>模型只标记互动类型。分值、限制、关系阶段和存档全部由游戏决定。</summary>
public sealed class AffectionService
{
    private readonly AffectionConfig config;
    private readonly AffectionData data;
    private readonly AffectionStore store;
    private readonly Func<DateTimeOffset> clock;
    private bool dirty;

    public int Value => data.currentValue;
    public int MaxValue => config.maxValue;
    public int DailyLimit => config.dailyGainLimit;
    public int TodayGain => Today(clock()) == data.lastDate ? data.todayGain : 0;
    public AffectionLevel Level => GetLevel(Value);
    public AffectionLevel UnlockedLevel => data.unlockedLevel;
    public string SavePath => store.FilePath;
    public int LastDelta { get; private set; }
    public string LastReason { get; private set; } = "尚未结算";

    public string LevelName => NameOf(Level);

    public static string NameOf(AffectionLevel level) => level switch
    {
        AffectionLevel.Acquaintance => "熟悉",
        AffectionLevel.Friend => "朋友",
        AffectionLevel.Trusted => "信赖",
        AffectionLevel.Intimate => "亲密",
        AffectionLevel.Bond => "羁绊",
        _ => "陌生"
    };

    public static AffectionService Open(AICharacterConfig character)
    {
        if (character.affectionConfig == null || string.IsNullOrWhiteSpace(character.characterId))
        {
            Debug.LogWarning("[好感度] 缺少角色 ID 或好感度配置，聊天照常进行。");
            return null;
        }

        var directory = Path.Combine(Application.persistentDataPath, "Affection");
        var store = new AffectionStore(directory, character.characterId);
        return new AffectionService(character.affectionConfig, store, () => DateTimeOffset.Now);
    }

    // 可替换的时钟和存档目录方便离线验证跨天、冷却与重新启动。
    internal AffectionService(AffectionConfig config, AffectionStore store, Func<DateTimeOffset> clock)
    {
        this.config = config;
        this.store = store;
        this.clock = clock;
        data = store.Load() ?? new AffectionData { currentValue = config.initialValue };
        data.rewards ??= new List<AffectionData.Reward>();
        data.rewards.RemoveAll(r => r == null || string.IsNullOrEmpty(r.eventName));
        int clamped = Mathf.Clamp(data.currentValue, 0, config.maxValue);
        // 从备份恢复后立即修复主存档，即使玩家没有再触发加减分。
        dirty = store.NeedsRepair || clamped != data.currentValue;
        data.currentValue = clamped;
        if (data.unlockedLevel < Level || data.unlockedLevel > AffectionLevel.Bond)
        {
            data.unlockedLevel = Level;
            dirty = true;
        }
        RefreshDay(clock());
        SaveIfNeeded();
    }

    public AffectionLevel GetLevel(int value)
    {
        if (value >= config.bondValue) return AffectionLevel.Bond;
        if (value >= config.intimateValue) return AffectionLevel.Intimate;
        if (value >= config.trustedValue) return AffectionLevel.Trusted;
        if (value >= config.friendValue) return AffectionLevel.Friend;
        if (value >= config.acquaintanceValue) return AffectionLevel.Acquaintance;
        return AffectionLevel.Stranger;
    }

    // 只展示本地定义的原因。未知标签和聊天原文都不写进存档。
    private static (int points, string reason) Evaluate(string eventName, bool hasContext) => eventName switch
    {
        "None" => (0, "普通对话"),
        "Care" => (1, "关心"),
        "Belittle" => (-1, "贬低"),
        "Insult" => (-2, "辱骂"),
        nameof(AffectionEvent.DeepExchange) or "Listen" or "RememberDetails" or "KeepPromise" or "IgnoreBoundary" when !hasContext
            => (0, "缺少前文或回忆"),
        nameof(AffectionEvent.DeepExchange) => (1, "深入交流"),
        "Listen" => (1, "倾听"),
        "RememberDetails" => (2, "记得细节"),
        "KeepPromise" => (3, "兑现约定"),
        "IgnoreBoundary" => (-3, "反复越界"),
        null or "" => (0, "模型未返回互动标签"),
        _ => (0, "模型返回了未知互动标签")
    };

    /// <summary>每个有效回复只结算一次，返回实际变化值。</summary>
    public int ApplyTurn(string input, string eventName, bool hasContext)
    {
        DateTimeOffset now = clock();
        RefreshDay(now);
        string normalized = Normalize(input);
        var (points, reason) = Evaluate(eventName, hasContext);
        if (normalized.Length == 0 || normalized.Contains("好感度") || normalized.Contains("刷好感") ||
            normalized.Contains("加好感") || normalized.Contains("deepexchange") ||
            normalized.Contains("affectionevent") || normalized.Contains("affectionchange"))
            (points, reason) = (0, "本轮不计入好感");

        LastReason = reason;
        LastDelta = points > 0
            ? Reward(eventName, normalized, points, now.ToUnixTimeSeconds())
            : Mathf.Max(points, -config.maxLossPerTurn, -data.currentValue);
        if (points < 0 && LastDelta == 0) LastReason = "已到最低值";

        if (LastDelta != 0)
        {
            data.currentValue += LastDelta;
            if (data.unlockedLevel < Level) data.unlockedLevel = Level;
            // 扣分不返还当天已经用掉的加分额度。
            if (LastDelta > 0) data.todayGain += LastDelta;
            dirty = true;
        }

        SaveIfNeeded();
        return LastDelta;
    }

    private int Reward(string eventName, string normalized, int points, long seconds)
    {
        if (data.currentValue >= config.maxValue) return SkipReward("已到最高值");
        if (data.todayGain >= config.dailyGainLimit) return SkipReward("今日加分已达上限");

        string hash = Hash128.Compute(normalized).ToString();
        foreach (var reward in data.rewards)
        {
            if (reward.inputHash == hash) return SkipReward("今日已为相同内容加分");
            if (reward.eventName == eventName && IsCoolingDown(reward, seconds))
                return SkipReward("同类互动冷却中");
        }

        data.rewards.Add(new AffectionData.Reward
        {
            eventName = eventName, inputHash = hash, utcSeconds = seconds
        });
        return Mathf.Min(points, config.maxGainPerTurn, config.dailyGainLimit - data.todayGain,
            config.maxValue - data.currentValue);
    }

    private int SkipReward(string reason)
    {
        LastReason = reason;
        return 0;
    }

    // 新观点可以连续出现。语义重复由模型比对前文，同日相同内容仍在本地去重。
    private bool IsCoolingDown(AffectionData.Reward reward, long seconds) =>
        reward.eventName != nameof(AffectionEvent.DeepExchange) &&
        seconds - reward.utcSeconds < config.positiveCooldownMinutes * 60L;

    private static string Normalize(string input)
    {
        if (string.IsNullOrWhiteSpace(input)) return string.Empty;
        var result = new StringBuilder(input.Length);
        foreach (char c in input)
            if (char.IsLetterOrDigit(c)) result.Append(char.ToLowerInvariant(c));
        return result.ToString();
    }

    private static string Today(DateTimeOffset now) =>
        now.ToString(AffectionStore.DateFormat, CultureInfo.InvariantCulture);

    private void RefreshDay(DateTimeOffset now)
    {
        string today = Today(now);
        if (data.lastDate == today) return;

        data.lastDate = today;
        data.todayGain = 0;
        // 午夜只重置当日奖励，刚发生的互动仍遵守实际经过时间。
        long seconds = now.ToUnixTimeSeconds();
        data.rewards.RemoveAll(r => !IsCoolingDown(r, seconds));
        foreach (var reward in data.rewards) reward.inputHash = null;
        dirty = true;
    }

    internal void SaveIfNeeded()
    {
        if (dirty && store.Save(data)) dirty = false;
    }
}
