
using System;
using System.Collections;
using UnityEngine;

public class AIMgr: SingletonMono<AIMgr>
{
    public AIConfig Config { get; private set; }
    
    public AICharacter Character { get; private set; }
    public bool IsWaitingForReply { get; private set; }
    public event Action CharacterUpdated;
    public event Action<bool> WaitingChanged;

    public void Init(AIConfig config, AICharacterConfig characterConfig)
    {
        if (config == null || characterConfig == null)
        {
            UIError.AINotReady.Show();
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
    
    public void Chat(string input, Action<string> onSuccess = null)
    {
        if (Config == null || Character == null)
        {
            UIError.AINotReady.Show();
            return;
        }
        if (IsWaitingForReply)
        {
            UIError.ReplyPending.Show();
            return;
        }
        if (string.IsNullOrWhiteSpace(input))
        {
            UIError.EmptyMessage.Show();
            return;
        }
        StartCoroutine(Request(input, onSuccess));
    }

    private IEnumerator Request(string input, Action<string> onSuccess)
    {
        string reply = null;
        IsWaitingForReply = true;
        try
        {
            WaitingChanged?.Invoke(true);
            yield return AIChatService.Chat(Config, Character, input, text => reply = text);
        }
        finally
        {
            IsWaitingForReply = false;
            WaitingChanged?.Invoke(false);
        }

        if (reply == null) yield break;
        CharacterUpdated?.Invoke();
        onSuccess?.Invoke(reply);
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
