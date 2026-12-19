using System;
using System.Collections;
using UnityEngine;

public sealed class MemNetApi
{
    private const string BaseUrl = "https://api.memnetai.com/v1/";
    private const string PlayerNamespace = "game_cultivation";
    private const string Speaker = "玩家";

    private readonly string agentName;
    private readonly string authorization;

    private MemNetApi(string characterId, string apiKey)
    {
        agentName = "npc_" + characterId;
        authorization = "Token " + apiKey;
    }

    public static MemNetApi Create(string characterId)
    {
        const string variable = "MEMNETAI_API_KEY";
        string key = Environment.GetEnvironmentVariable(variable);
#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN
        // Hub 可能在配置密钥之前就已启动，新启动的游戏进程也可能继承旧的环境。
        if (string.IsNullOrWhiteSpace(key))
        {
            try
            {
                key = Environment.GetEnvironmentVariable(variable, EnvironmentVariableTarget.User);
            }
            catch (Exception ex) when (ex is NotSupportedException || ex is System.Security.SecurityException)
            {
                Debug.LogWarning("[MemNet] 无法读取 Windows 用户环境变量，请重启启动器。");
            }
        }
#endif
        if (string.IsNullOrWhiteSpace(key) || string.IsNullOrWhiteSpace(characterId))
        {
            Debug.LogWarning("[MemNet] 缺少 MEMNETAI_API_KEY 或角色 ID，已跳过长期记忆。");
            return null;
        }

        return new MemNetApi(characterId.Trim(), key.Trim());
    }

    // 读。没有返回可用回忆时，调用方继续用原始输入聊天。
    public IEnumerator Recall(string input, Action<string> onRecall)
    {
        if (string.IsNullOrWhiteSpace(input)) yield break;

        var body = new RecallRequest { memoryAgentName = agentName, query = input };
        yield return AIHttpClient.Post(
            BaseUrl + "recall", JsonUtility.ToJson(body), authorization,
            json =>
            {
                var reply = Parse(json, "回忆");
                if (reply == null) return;
                string prompt = reply.data.memoryPrompt;
                if (string.IsNullOrWhiteSpace(prompt))
                {
                    Debug.Log("[MemNet] 未返回回忆文本，本轮照常聊天。");
                    return;
                }

                Debug.Log($"[MemNet] 收到回忆文本，长度 {prompt.Length}。");
                onRecall?.Invoke(prompt);
            },
            error => WarnHttp("回忆", error),
            timeoutSeconds: 5);
    }

    // 只等待 MemNet 接收任务。服务端的记忆分析可在游戏退出后继续。
    public IEnumerator Remember(string input, string answer)
    {
        if (string.IsNullOrWhiteSpace(input) || string.IsNullOrWhiteSpace(answer))
            yield break;

        var body = new MemoriesRequest
        {
            memoryAgentName = agentName,
            messages = new[]
            {
                new Message { role = "user", character = Speaker, content = input },
                new Message { role = "assistant", content = answer }
            }
        };
        yield return AIHttpClient.Post(
            BaseUrl + "memories", JsonUtility.ToJson(body), authorization,
            json =>
            {
                var reply = Parse(json, "写入");
                if (reply == null) return;
                if (!string.IsNullOrWhiteSpace(reply.data.taskId))
                {
                    Debug.Log("[MemNet] 记忆任务已提交，等待云端分析。");
                    return;
                }

                var info = reply.data.memoriesInfo;
                if (info != null)
                    Debug.Log($"[MemNet] 分析完成，新增 {info.newMemoryCount} 条记忆。");
                else
                    Debug.LogWarning($"[MemNet] 未确认记忆提交结果，请查后台日志。code={reply.code}");
            },
            error => WarnHttp("写入", error),
            timeoutSeconds: 15);
    }

    private static Reply Parse(string json, string action)
    {
        try
        {
            var reply = JsonUtility.FromJson<Reply>(json);
            if (reply?.data != null) return reply;
            Debug.LogWarning($"[MemNet] {action}响应缺少 data，请查后台日志。code={reply?.code}");
        }
        catch (ArgumentException)
        {
            Debug.LogWarning($"[MemNet] {action}响应 JSON 无法解析。");
        }
        return null;
    }

    private static void WarnHttp(string action, string error)
    {
        // AIHttpClient 的错误以 HTTP 状态码开头。不要把整个响应体打印到控制台。
        int.TryParse(error?.Split(' ')[0], out int status);
        string reason = status == 0 ? "网络异常或超时" : $"HTTP {status}";
        Debug.LogWarning($"[MemNet] {action}失败，{reason}。本轮聊天继续。");
    }

    // JsonUtility 序列化字段。C# 的 @namespace 会在 JSON 中写成 namespace。
    [Serializable]
    private class RecallRequest
    {
        public string @namespace = PlayerNamespace;
        public string memoryAgentName;
        public string query;
        public string character = Speaker;
        public int recallDeep = 1;
    }

    [Serializable]
    private class MemoriesRequest
    {
        public string @namespace = PlayerNamespace;
        public string memoryAgentName;
        public Message[] messages;
        public string language = "zh-CN";
        public int asyncMode = 1;
    }

    [Serializable]
    private class Message
    {
        public string role;
        public string character;
        public string content;
    }

    [Serializable]
    private class Reply
    {
        public string code;
        public Data data;
    }

    [Serializable]
    private class Data
    {
        public string memoryPrompt;
        public string taskId;
        public MemoriesInfo memoriesInfo;
    }

    [Serializable]
    private class MemoriesInfo
    {
        public int newMemoryCount;
    }
}
