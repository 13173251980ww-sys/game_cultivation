using UnityEngine;

[CreateAssetMenu(
    fileName = "AICharacterConfig",
    menuName = "AI/Character Config")]
public class AICharacterConfig : ScriptableObject
{
    [Header("基础信息")] public string characterId;
    
    public string characterName;
    
    [Header("人格设定")]
    [TextArea(5,20)]
    public string personality;
    
    [TextArea(5, 20)] public string background;
    
    [TextArea(5, 20)] public string speakingStyle;
    
    [Header("语音设定")]
    public string voiceId;

    [Header("好感度配置")]
    public AffectionConfig affectionConfig;
}
