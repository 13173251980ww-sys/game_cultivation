using System;

// 同一组名字用于约束模型返回值和本地校验。分值只能由 AffectionService 决定。
internal enum AffectionEvent
{
    None, Care, Listen, RememberDetails, KeepPromise, Belittle, Insult, IgnoreBoundary, DeepExchange
}

[Serializable]
public class AIResponse
{
    public string text;

    public string voiceText;

    public string affectionEvent;

    internal static bool TryRead(LLMResponse.Choice choice, out AIResponse reply, out UIError error)
    {
        reply = null;
        error = UIError.InteractionInvalid;
        var calls = choice?.message?.tool_calls;
        if (choice?.finish_reason != "tool_calls" || calls == null || calls.Length != 1 ||
            calls[0]?.type != "function") return false;

        var function = calls[0].function;
        if (function?.name != DialogueRequest.FunctionName || string.IsNullOrWhiteSpace(function.arguments))
            return false;

        AIResponse candidate;
        try { candidate = UnityEngine.JsonUtility.FromJson<AIResponse>(function.arguments); }
        catch (ArgumentException) { return false; }

        if (string.IsNullOrWhiteSpace(candidate?.affectionEvent) ||
            !Enum.IsDefined(typeof(AffectionEvent), candidate.affectionEvent)) return false;
        if (string.IsNullOrWhiteSpace(candidate.text))
        {
            error = UIError.ReplyTextMissing;
            return false;
        }
        if (string.IsNullOrWhiteSpace(candidate.voiceText))
        {
            error = UIError.ReplyInvalid;
            return false;
        }
        reply = candidate;
        return true;
    }

    // 模型的事件标签只供本轮结算。历史消息只保留双语台词。
    public string ToDialogueJson()
    {
        return UnityEngine.JsonUtility.ToJson(new Dialogue { text = text, voiceText = voiceText });
    }

    [Serializable]
    private class Dialogue
    {
        public string text;
        public string voiceText;
    }
}
