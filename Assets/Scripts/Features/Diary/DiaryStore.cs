using System;
using System.Globalization;
using System.IO;
using UnityEngine;

/// <summary>每个角色一本日记。主文件和备份均为 Unity JsonUtility 生成的本地 JSON。</summary>
internal sealed class DiaryStore
{
    internal const string TimeFormat = "yyyy-MM-dd HH:mm";
    internal string FilePath { get; }
    private string Backup => FilePath + ".bak";
    private readonly Action<string> warn;
    private bool preserveBackup;

    internal DiaryStore(string directory, string characterId, Action<string> reportWarning = null)
    {
        FilePath = Path.Combine(directory, "character_" + Uri.EscapeDataString(characterId.Trim()) + ".json");
        warn = reportWarning ?? Debug.LogWarning;
    }

    internal DiaryData Load(out bool recovered)
    {
        var data = Read(FilePath);
        preserveBackup = data == null && File.Exists(FilePath);
        recovered = false;
        if (data != null) return data;

        data = Read(Backup);
        if (data == null) return new DiaryData();
        recovered = true;
        warn("[日记] 已从备份恢复日记。");
        return data;
    }

    private DiaryData Read(string file)
    {
        if (!File.Exists(file)) return null;
        try
        {
            // 只有成功聊过才会建档，每轮都必须能在已写篇数或待写素材中找到。
            var data = JsonUtility.FromJson<DiaryData>(File.ReadAllText(file));
            if (data?.entries != null && data.pending != null && data.totalTurns > 0 &&
                data.totalTurns == (long)data.entries.Count * DiaryService.TurnsPerEntry + data.pending.Count &&
                data.entries.TrueForAll(e => e != null && ValidTime(e.time) && !string.IsNullOrWhiteSpace(e.body)) &&
                data.pending.TrueForAll(t => t != null && ValidTime(t.time) &&
                    !string.IsNullOrWhiteSpace(t.player) && !string.IsNullOrWhiteSpace(t.character)))
                return data;

            warn("[日记] 文件内容不完整，将尝试其他副本。");
        }
        catch (Exception ex) when (IsStorageError(ex))
        {
            warn($"[日记] 读取失败（{ex.GetType().Name}）。");
        }
        return null;
    }

    private static bool ValidTime(string time) =>
        DateTime.TryParseExact(time, TimeFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out _);

    internal bool Save(DiaryData data, bool finishedEntry)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath));
            string temp = FilePath + ".tmp";
            File.WriteAllText(temp, JsonUtility.ToJson(data));
            if (File.Exists(FilePath))
                File.Replace(temp, FilePath, preserveBackup ? FilePath + ".invalid" : Backup);
            else
                File.Move(temp, FilePath);

            preserveBackup = false;
            // 结稿时备份也换成已结稿版本，避免保留用过的对话或恢复后重复生成。
            if (finishedEntry) File.Copy(FilePath, Backup, true);
            return true;
        }
        catch (Exception ex) when (IsStorageError(ex))
        {
            warn($"[日记] 保存失败（{ex.GetType().Name}），已暂存于内存中。");
            return false;
        }
    }

    private static bool IsStorageError(Exception ex) =>
        ex is IOException || ex is UnauthorizedAccessException || ex is ArgumentException ||
        ex is NotSupportedException || ex is System.Security.SecurityException;
}
