using System;

[Serializable]
public class LLMResponse
{
    public Choice[] choices;

    [Serializable]
    public class Choice
    {
        public string finish_reason;
        public Message message;
    }

    [Serializable]
    public class Message
    {
        public string role;
        public string content;
        public ToolCall[] tool_calls;
    }

    [Serializable]
    public class ToolCall
    {
        public string type;
        public Function function;
    }

    [Serializable]
    public class Function
    {
        public string name;
        public string arguments;
    }
}
