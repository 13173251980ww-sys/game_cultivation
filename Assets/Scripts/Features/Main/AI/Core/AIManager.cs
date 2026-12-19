
using System;
using UnityEngine;

public class AIMgr: SingletonMono<AIMgr>
{
    public AIConfig Config { get; private set; }
    
    public AICharacter Character { get; private set; }
    public bool IsWaitingForReply { get; private set; }
    public event Action CharacterUpdated;

    public void Init(AIConfig config, AICharacterConfig characterConfig)
    {
        if (config == null || characterConfig == null)
        {
            Debug.LogError("AI配置为空");
            return;
        }

        Config = config;
        if (Character?.Config != characterConfig)
        {
            SaveCharacter();
            Character = new AICharacter(characterConfig);
            // 上次退出时可能还有一篇正在写。明确失败的请求留给下一批或手动重试。
            if (Character.Diary?.ShouldResume == true)
                StartCoroutine(Character.Diary.WritePending(config));
        }
        CharacterUpdated?.Invoke();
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
        
        if (IsWaitingForReply)
        {
            onError("请等上一条消息回复后再发送");
            return;
        }

        IsWaitingForReply = true;
        StartCoroutine(AIChatService.Chat(Config, Character, input,
            reply =>
            {
                IsWaitingForReply = false;
                CharacterUpdated?.Invoke();
                onSuccess?.Invoke(reply);
            },
            error =>
            {
                IsWaitingForReply = false;
                onError(error);
            }));
    }

    private void SaveCharacter()
    {
        Character?.Affection?.SaveIfNeeded();
        Character?.Diary?.SaveIfNeeded();
    }

    private void OnApplicationPause(bool paused)
    {
        if (paused) SaveCharacter();
    }

    private void OnApplicationQuit() => SaveCharacter();
}
