using System;

[Serializable]
public class AIResponse
{
    public string text;

    public string voiceText;

    public string affectionEvent;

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
