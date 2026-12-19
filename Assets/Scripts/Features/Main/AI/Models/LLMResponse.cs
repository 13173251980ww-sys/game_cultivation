using System;

[Serializable]
public class LLMResponse
{
    public Choice[] choices;

    [Serializable]
    public class Choice
    {
        public AIMessage message;
    }
}