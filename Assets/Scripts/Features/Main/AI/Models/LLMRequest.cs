using System;
using System.Collections.Generic;

[Serializable]
public abstract class LLMRequest
{
    public string model;

    public List<AIMessage> messages = new List<AIMessage>();

    public float temperature;

    public Thinking thinking = new Thinking();

    [Serializable]
    public class Thinking
    {
        public string type = "disabled";
    }
}

// 日记和对话的响应协议互斥。单独建模避免 JsonUtility 发送空的 tools 或 response_format。
[Serializable]
public sealed class DiaryRequest : LLMRequest
{
    public ResponseFormat response_format = new ResponseFormat();

    [Serializable]
    public class ResponseFormat
    {
        public string type = "json_object";
    }
}

/// <summary>一次对话只生成一组参数，游戏不执行模型指定的操作，也不回传工具结果。</summary>
[Serializable]
internal sealed class DialogueRequest : LLMRequest
{
    internal const string FunctionName = "reply_to_player";
    public Tool[] tools = { new Tool() };
    public ToolChoice tool_choice = new ToolChoice();

    [Serializable]
    public class ToolChoice
    {
        public string type = "function";
        public FunctionNameOnly function = new FunctionNameOnly();
    }

    [Serializable]
    public class FunctionNameOnly
    {
        public string name = FunctionName;
    }

    [Serializable]
    public class Tool
    {
        public string type = "function";
        public Function function = new Function();
    }

    [Serializable]
    public class Function
    {
        public string name = FunctionName;
        public string description = "仅判定本次玩家发言的互动类型，并用角色口吻生成双语台词。";
        public bool strict = true;
        public Parameters parameters = new Parameters();
    }

    [Serializable]
    public class Parameters
    {
        public string type = "object";
        public Properties properties = new Properties();
        public string[] required = { nameof(AIResponse.affectionEvent), nameof(AIResponse.text), nameof(AIResponse.voiceText) };
        public bool additionalProperties = false;
    }

    [Serializable]
    public class Properties
    {
        public Interaction affectionEvent = new Interaction();
        public TextField text = new TextField { description = "简体中文台词" };
        public TextField voiceText = new TextField { description = "同一句台词的自然日语口语" };
    }

    [Serializable]
    public class TextField
    {
        public string type = "string";
        public string description;
    }

    [Serializable]
    public class Interaction
    {
        public string type = "string";
        public string[] @enum = Enum.GetNames(typeof(AffectionEvent));
    }
}
