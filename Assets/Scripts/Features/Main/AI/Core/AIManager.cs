
using System;
using UnityEngine;

public class AIMgr: SingletonMono<AIMgr>
{
    public AIConfig Config { get; private set; }
    
    public AICharacter Character { get; private set; }

    public void Init(AIConfig config, AICharacterConfig characterConfig)
    {
        if (config == null || characterConfig == null)
        {
            Debug.LogError("AI配置为空");
            return;
        }

        Config = config;
        if (Character?.Config != characterConfig)
            Character = new AICharacter(characterConfig);
    }
    
    public void Chat(
        string input,
        Action<string> onSuccess,
        Action<string> onError = null)
    {
        onError ??= error => Debug.LogError(error);

        if (Config == null || Character == null)
        {
            onError("AI尚未初始化");
            return;
        }
        
        StartCoroutine(AIChatService.Chat(
            Config,
            Character,
            input,
            onSuccess,
            onError));
    }
}
