using System;
using System.Collections.Generic;

/// <summary>一篇日记的落款是第八轮成功回复时的本地时间。</summary>
[Serializable]
public sealed class DiaryEntry
{
    public string time;
    public string body;
}

[Serializable]
internal sealed class DiaryTurn
{
    public string time;
    public string player;
    public string character;
    public string relationship;
}

/// <summary>正文和待写对话一起保存。写成一篇时，同时移除对应的八轮素材。</summary>
[Serializable]
internal sealed class DiaryData
{
    // 独立校验正文和素材是否齐全，缺失列表时 JsonUtility 可能生成空列表。
    public int totalTurns;
    public List<DiaryEntry> entries = new List<DiaryEntry>();
    public List<DiaryTurn> pending = new List<DiaryTurn>();
    public bool failed;
}
