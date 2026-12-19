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
        Action<string> onSuccess,
        Action<string> onError)
    {
        if (string.IsNullOrWhiteSpace(input))
        {
            onError?.Invoke("输入内容不能为空");
            yield break;
        }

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

        // 保存AI回答
        AIResponse response = null;

        // 请求大语言模型
        yield return LLMApi.Chat(
            config,
            request,
            result =>
            {
                if (string.IsNullOrWhiteSpace(result))
                {
                    onError?.Invoke("AI返回内容为空");
                    return;
                }

                try
                {
                    response = JsonUtility.FromJson<AIResponse>(result);
                }
                catch (Exception e)
                {
                    onError?.Invoke("AI回答解析失败：" + e.Message);
                    return;
                }

                if (response == null ||
                    string.IsNullOrWhiteSpace(response.text))
                {
                    response = null;
                    onError?.Invoke("AI回答缺少中文内容");
                    return;
                }

                // 本轮已经按原关系生成回答，结算后的阶段从下一轮开始生效。
                character.Affection?.ApplyTurn(input, response.affectionEvent, hasContext);
                character.AddTurn(input, response.ToDialogueJson());
                if (memory != null && memory.QueueTurn(input, response.text))
                    AIMgr.Instance.StartCoroutine(memory.SubmitBatches());

                var diary = character.Diary;
                if (diary != null && diary.AddTurn(input, response.text, character.Affection?.LevelName, DateTime.Now))
                    AIMgr.Instance.StartCoroutine(diary.WritePending(config));

                // 不等待记忆写入、日记或语音合成。
                onSuccess?.Invoke(response.text);
            },
            onError);

        // 检查是否存在日语回答
        if (response == null ||
            string.IsNullOrWhiteSpace(response.voiceText))
        {
            yield break;
        }

        Debug.Log("日语回答：" + response.voiceText);

        // 合成并播放语音
        yield return TTSApi.Generate(
            config,
            response.voiceText,
            character.Config.voiceId,
            url =>
            {
                AIAudioPlayer.Instance.Play(url);
            },
            error =>
            {
                Debug.LogError("语音合成失败：" + error);
            });
    }
}
