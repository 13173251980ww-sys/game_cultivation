using UnityEngine;

[CreateAssetMenu(
    fileName = "AIConfig",
    menuName = "AI/AI Config")]
public class AIConfig : ScriptableObject
{
    [Header("大语言模型配置")]
    [Tooltip("角色对话使用 DeepSeek 严格工具调用。")]
    public string dialogueUrl = "https://api.deepseek.com/beta/chat/completions";

    [Tooltip("日记使用正式接口的 JSON 模式。")]
    public string llmUrl;

    public string llmModel;

    [Range(0, 2)]
    public float temperature = 0.8f;
    
    [Header("语音模型配置")]
    public string ttsUrl;

    public string ttsModel = "cosyvoice-v3.5-flash";
}
