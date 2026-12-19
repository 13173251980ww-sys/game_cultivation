using System;
using System.Globalization;
using System.IO;
using UnityEngine;

/// <summary>每个角色一份 JSON。保留上一次有效存档，避免写入中断导致数据丢失。</summary>
internal sealed class AffectionStore
{
    internal const string DateFormat = "yyyy-MM-dd";
    internal const string IncompleteWarning = "[好感度] 存档内容不完整，已跳过。";
    internal const string RestoredWarning = "[好感度] 已恢复上一次有效存档。";
    private readonly Action<string> reportWarning;
    internal string FilePath { get; }
    private string BackupPath => FilePath + ".bak";
    internal bool NeedsRepair { get; private set; }

    internal AffectionStore(string directory, string characterId, Action<string> reportWarning = null)
    {
        FilePath = Path.Combine(directory, "character_" + Uri.EscapeDataString(characterId.Trim()) + ".json");
        // 只允许当前存档实例接管警告，避免离线验证影响游戏的控制台输出。
        this.reportWarning = reportWarning ?? Debug.LogWarning;
    }

    internal AffectionData Load()
    {
        var data = Read(FilePath);
        NeedsRepair = data == null;
        if (data != null) return data;

        data = Read(BackupPath);
        if (data != null)
            reportWarning(RestoredWarning);
        return data;
    }

    private AffectionData Read(string path)
    {
        if (!File.Exists(path)) return null;
        try
        {
            // 空对象或缺字段的记录不能被误判为零好感度。
            var data = new AffectionData { currentValue = -1, todayGain = -1 };
            JsonUtility.FromJsonOverwrite(File.ReadAllText(path), data);
            if (data.currentValue >= 0 && data.todayGain >= 0 &&
                DateTime.TryParseExact(data.lastDate, DateFormat, CultureInfo.InvariantCulture,
                    DateTimeStyles.None, out _))
                return data;
        }
        catch (Exception e) when (IsFileError(e))
        {
            reportWarning($"[好感度] 读取存档失败（{e.GetType().Name}）。");
            return null;
        }

        reportWarning(IncompleteWarning);
        return null;
    }

    internal bool Save(AffectionData data)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath));
            string temp = FilePath + ".tmp";
            File.WriteAllText(temp, JsonUtility.ToJson(data, true));
            if (File.Exists(FilePath))
                File.Replace(temp, FilePath, NeedsRepair ? FilePath + ".invalid" : BackupPath);
            else
                File.Move(temp, FilePath);

            NeedsRepair = false;
            return true;
        }
        catch (Exception e) when (IsFileError(e))
        {
            reportWarning($"[好感度] 存档失败（{e.GetType().Name}），暂保留在内存中，下次再试。");
            return false;
        }
    }

    private static bool IsFileError(Exception e) =>
        e is IOException || e is UnauthorizedAccessException || e is ArgumentException ||
        e is NotSupportedException || e is System.Security.SecurityException;
}
