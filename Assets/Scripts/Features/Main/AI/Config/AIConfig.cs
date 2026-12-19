using UnityEngine;

[CreateAssetMenu(
    fileName = "AIConfig",
    menuName = "AI/AI Config")]
public class AIConfig : ScriptableObject
{
    [Header("大语言模型配置")]
    public string llmUrl;

    public string llmModel;

    [Range(0, 2)]
    public float temperature = 0.8f;
    
    [Header("语音模型配置")]
    public string ttsUrl;

    public string ttsModel = "cosyvoice-v3.5-flash";
}
