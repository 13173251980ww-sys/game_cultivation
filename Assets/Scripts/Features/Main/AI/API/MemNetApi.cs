using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

public sealed class MemNetApi
{
    private const string BaseUrl = "https://api.memnetai.com/v1/";
    private const string PlayerNamespace = "game_cultivation";
    private const string Speaker = "玩家";
    private const int TurnsPerBatch = 8;

    private readonly string agentName;
    private readonly string authorization;
    private readonly string pendingPath;
    private readonly List<Turn> pending;
    private bool submitting;

    private MemNetApi(string characterId, string apiKey)
    {
        agentName = "npc_" + characterId;
        authorization = "Token " + apiKey;
        pendingPath = Path.Combine(Application.persistentDataPath, "MemNet",
            PlayerNamespace + "_" + Uri.EscapeDataString(agentName) + ".json");
        pending = LoadPending();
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

    // 独立累计新的一问一答。短期记忆是滚动窗口，不能用它的长度判断何时提交。
    public bool QueueTurn(string input, string answer)
    {
        if (string.IsNullOrWhiteSpace(input) || string.IsNullOrWhiteSpace(answer))
            return false;

        pending.Add(new Turn { input = input, answer = answer });
        SavePending();
        return !submitting && pending.Count >= TurnsPerBatch;
    }

    // 一次只发一批。等待回执期间追加的对话留给下一批。
    public IEnumerator SubmitBatches()
    {
        if (submitting) yield break;
        submitting = true;
        try
        {
            while (pending.Count >= TurnsPerBatch)
            {
                var batch = pending.GetRange(0, TurnsPerBatch);
                pending.RemoveRange(0, TurnsPerBatch);
                string unconfirmedPath = MarkSubmitting(batch);
                bool accepted = false;
                yield return Remember(batch, () => accepted = true);
                if (accepted)
                    DeleteCache(unconfirmedPath);
                else
                    Debug.LogWarning("[MemNet] 这 8 轮未确认提交，请核对后台记录，不会自动重发。");
            }
        }
        finally
        {
            submitting = false;
        }
    }

    private IEnumerator Remember(List<Turn> batch, Action onAccepted)
    {
        var messages = new Message[batch.Count * 2];
        for (int i = 0; i < batch.Count; i++)
        {
            messages[2 * i] = new Message { role = "user", character = Speaker, content = batch[i].input };
            messages[2 * i + 1] = new Message { role = "assistant", content = batch[i].answer };
        }

        var body = new MemoriesRequest { memoryAgentName = agentName, messages = messages };
        yield return AIHttpClient.Post(
            BaseUrl + "memories", JsonUtility.ToJson(body), authorization,
            json =>
            {
                var reply = Parse(json, "写入");
                if (reply == null) return;
                if (!string.IsNullOrWhiteSpace(reply.data.taskId))
                {
                    onAccepted();
                    Debug.Log($"[MemNet] 已提交 {batch.Count} 轮对话，等待云端分析。");
                    return;
                }

                var info = reply.data.memoriesInfo;
                if (info != null)
                {
                    onAccepted();
                    Debug.Log($"[MemNet] 分析完成，新增 {info.newMemoryCount} 条记忆。");
                }
                else
                    Debug.LogWarning($"[MemNet] 未确认记忆提交结果，请查后台日志。code={reply.code}");
            },
            error => WarnHttp("写入", error),
            timeoutSeconds: 15);
    }

    [Serializable]
    private class Turn
    {
        public string input;
        public string answer;
    }

    [Serializable]
    private class Conversation
    {
        public List<Turn> turns;
    }

    // 未满 8 轮时可在下次启动继续累计。只缓存玩家原话与中文回复。
    private List<Turn> LoadPending()
    {
        try
        {
            if (File.Exists(pendingPath))
            {
                var saved = JsonUtility.FromJson<Conversation>(File.ReadAllText(pendingPath));
                if (saved?.turns != null && saved.turns.TrueForAll(t => t != null &&
                    !string.IsNullOrWhiteSpace(t.input) && !string.IsNullOrWhiteSpace(t.answer)))
                    return saved.turns;

                Debug.LogWarning("[MemNet] 本地待提交记录格式异常，本次从新对话开始。");
            }
        }
        catch (Exception ex) when (IsCacheError(ex))
        {
            Debug.LogWarning("[MemNet] 无法读取本地待提交记录，本次从新对话开始。");
        }
        return new List<Turn>();
    }

    private static bool IsCacheError(Exception ex) =>
        ex is IOException || ex is UnauthorizedAccessException || ex is NotSupportedException || ex is ArgumentException;

    private void SavePending()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(pendingPath));
            string temp = pendingPath + ".tmp";
            File.WriteAllText(temp, JsonUtility.ToJson(new Conversation { turns = pending }));
            if (File.Exists(pendingPath))
                File.Replace(temp, pendingPath, null);
            else
                File.Move(temp, pendingPath);
        }
        catch (Exception ex) when (IsCacheError(ex))
        {
            Debug.LogWarning("[MemNet] 无法更新本地缓存，退出后可能无法恢复待提交对话。");
        }
    }

    // 服务端不保证重复提交只记一次。发送前单独保存本批，只有收到确认才清除。
    private string MarkSubmitting(List<Turn> batch)
    {
        string path = pendingPath + "." + Guid.NewGuid().ToString("N") + ".unconfirmed";
        try
        {
            if (pending.Count == 0)
                File.Move(pendingPath, path);
            else
            {
                File.WriteAllText(path, JsonUtility.ToJson(new Conversation { turns = batch }));
                SavePending();
            }
            return path;
        }
        catch (Exception ex) when (IsCacheError(ex))
        {
            Debug.LogWarning("[MemNet] 未能在本地标记待确认记录，请核对提交结果。");
            return null;
        }
    }

    private static void DeleteCache(string path)
    {
        if (path == null) return;
        try
        {
            File.Delete(path);
        }
        catch (Exception ex) when (IsCacheError(ex))
        {
            Debug.LogWarning("[MemNet] 记忆已提交，但本地副本清理失败。");
        }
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
