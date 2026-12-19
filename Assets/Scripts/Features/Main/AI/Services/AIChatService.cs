using System;
using System.Collections;
using UnityEngine;

public static class AIChatService
{
    [Serializable]
    private class PlayerTurn
    {
        public string memory;
        public string input;
    }

    public static IEnumerator Chat(
        AIConfig config,
        AICharacter character,
        string input,
        Action<string> onSuccess)
    {
        // 创建请求
        LLMRequest request = new LLMRequest
        {
            model = config.llmModel,
            temperature = config.temperature
        };

        // 回忆失败或超时不影响本轮回复。
        var memory = character.Memory;
        string memoryPrompt = null;
        if (memory != null)
            yield return memory.Recall(input, value => memoryPrompt = value);

        // 只在本轮 user 消息中附带回忆，避免把历史文本当成系统指令或再次存入记忆。
        bool hasRecall = !string.IsNullOrWhiteSpace(memoryPrompt);
        bool hasContext = hasRecall || character.HasRecentMessages;
        string systemPrompt = AIPromptService.BuildSystemPrompt(character, hasRecall);
        string userContent = input;
        if (hasRecall)
        {
            userContent = JsonUtility.ToJson(new PlayerTurn
            {
                memory = memoryPrompt,
                input = input
            });
        }

        request.messages.Add(
            new AIMessage("system", systemPrompt));

        request.messages.AddRange(character.RecentMessages);
        request.messages.Add(new AIMessage("user", userContent));

        // 底层已把失败原因交给统一提示。只有成功回复才进入结算流程。
        string result = null;
        yield return LLMApi.Chat(config, request, json => result = json);
        if (result == null) yield break;

        AIResponse response;
        try
        {
            response = JsonUtility.FromJson<AIResponse>(result);
        }
        catch (ArgumentException)
        {
            UIError.ReplyInvalid.Show();
            yield break;
        }
        if (string.IsNullOrWhiteSpace(response?.text))
        {
            UIError.ReplyTextMissing.Show();
            yield break;
        }

        // 本轮已经按原关系生成回答，结算后的阶段从下一轮开始生效。
        character.Affection?.ApplyTurn(input, response.affectionEvent, hasContext);
        character.AddTurn(input, response.ToDialogueJson());
        if (memory != null && memory == character.Memory && memory.QueueTurn(input, response.text))
            AIMgr.Instance.StartCoroutine(memory.SubmitBatches());

        var diary = character.Diary;
        if (diary != null && diary.AddTurn(input, response.text, character.Affection?.LevelName, DateTime.Now))
            AIMgr.Instance.StartCoroutine(diary.WritePending(config));

        onSuccess?.Invoke(response.text);

        // 语音单独合成。失败时提示原因，已经成功的文本不重发、不重复结算。
        if (!string.IsNullOrWhiteSpace(response.voiceText))
            AIMgr.Instance.StartCoroutine(TTSApi.Generate(config, response.voiceText,
                character.Config.voiceId, url => AIAudioPlayer.Instance.Play(url)));
    }
}
