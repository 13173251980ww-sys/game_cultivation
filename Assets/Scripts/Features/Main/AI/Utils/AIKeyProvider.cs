using System;

internal static class AIKeyProvider
{
    // 如果 Unity Hub 在配置密钥之前已启动，进程继承的环境中可能还没有该变量。
    internal static string Read(string variable)
    {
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
