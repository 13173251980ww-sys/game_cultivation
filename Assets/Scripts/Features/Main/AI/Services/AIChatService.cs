using System;
using System.Collections;
using UnityEngine;

public static class AIChatService
{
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

        // 构建人格提示词
        string systemPrompt =
            AIPromptService.BuildSystemPrompt(character);

        request.messages.Add(
            new AIMessage("system", systemPrompt));

        request.messages.Add(
            new AIMessage("user", input));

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

                // 立即返回中文回答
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