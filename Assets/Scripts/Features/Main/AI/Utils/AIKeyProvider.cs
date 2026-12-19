using System;
using UnityEngine;

[Serializable]
internal sealed class AIUserSettings
{
    public string deepSeek = "";
    public string memNet = "";
    public string memorySlot = "";
    public string dashScope = "";
    public string voiceId = "";

    internal bool Empty => string.IsNullOrEmpty(deepSeek) && string.IsNullOrEmpty(memNet)
        && string.IsNullOrEmpty(dashScope) && string.IsNullOrEmpty(voiceId);
}

internal static class AIKeyProvider
{
    private static AIUserSettings saved;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Reset() => saved = null;

    // 只把玩家自己保存的值交给设置面板。环境变量永远不回填到 UI。
    internal static bool TryLoad(out AIUserSettings settings)
    {
        if (saved == null)
        {
            try
            {
                string json = DeviceSettingsStore.Load();
                saved = string.IsNullOrEmpty(json) ? new AIUserSettings() : JsonUtility.FromJson<AIUserSettings>(json);
            }
            catch (Exception)
            {
                // 原生异常可能包含设备信息。保留旧存储，允许下次解锁设备后重新读取。
                saved = null;
            }
        }
        settings = saved;
        return saved != null;
    }

    internal static bool TrySave(AIUserSettings settings)
    {
        if (!TryLoad(out var previous)) return false;
        // 切换记忆服务密钥时隔离待上传记录，避免向另一个账号提交旧对话。
        settings.memorySlot = string.IsNullOrEmpty(settings.memNet) ? "" :
            settings.memNet == previous.memNet && !string.IsNullOrEmpty(previous.memorySlot)
                ? previous.memorySlot : Guid.NewGuid().ToString("N");
        try
        {
            DeviceSettingsStore.Save(settings.Empty ? "" : JsonUtility.ToJson(settings));
            saved = settings;
            return true;
        }
        catch (Exception)
        {
            return false;
        }
    }

    internal static string VoiceOr(string fallback) =>
        TryLoad(out var data) && !string.IsNullOrWhiteSpace(data.voiceId) ? data.voiceId : fallback;

    internal static string Read(string variable)
    {
        if (TryLoad(out var data))
        {
            string value = variable switch
            {
                "DEEPSEEK_API_KEY" => data.deepSeek,
                "MEMNETAI_API_KEY" => data.memNet,
                "DASHSCOPE_API_KEY" => data.dashScope,
                _ => null
            };
            if (!string.IsNullOrWhiteSpace(value)) return value;
        }

        // Unity Hub 可能早于环境变量启动。
        string key = Environment.GetEnvironmentVariable(variable);
#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN
        try
        {
            if (string.IsNullOrWhiteSpace(key))
                key = Environment.GetEnvironmentVariable(variable, EnvironmentVariableTarget.User);
            if (string.IsNullOrWhiteSpace(key))
                key = Environment.GetEnvironmentVariable(variable, EnvironmentVariableTarget.Machine);
        }
        catch (Exception e) when (e is NotSupportedException || e is System.Security.SecurityException)
        {
            // 受限运行环境中保留进程变量的原始结果，由调用方提示缺少配置。
        }
#endif
        return key?.Trim();
    }
}
