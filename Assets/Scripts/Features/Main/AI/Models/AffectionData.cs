using System;
using System.Collections.Generic;

/// <summary>
/// 角色的好感度存档数据。关系等级由当前好感度和配置中的阈值计算。
/// </summary>
[Serializable]
public class AffectionData
{
    /// <summary>当前好感度。</summary>
    public int currentValue;

    /// <summary>今日累计增加的好感度。</summary>
    public int todayGain;

    /// <summary>上次统计的本地日期，格式为 yyyy-MM-dd。</summary>
    public string lastDate;

    // 只保存去重和冷却所需的信息，不在好感度存档中保存聊天原文。
    public List<Reward> rewards = new List<Reward>();

    [Serializable]
    public class Reward
    {
        public string eventName;
        public string inputHash;
        public long utcSeconds;
    }
}
