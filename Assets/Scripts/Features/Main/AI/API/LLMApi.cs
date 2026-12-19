using System;
using System.Collections;
using UnityEngine;

public static class LLMApi
{
    public static IEnumerator Chat(
        AIConfig config,
        LLMRequest request,
        Action<string> onSuccess,
        Action<string> onError)
    {
        string apiKey = Environment.GetEnvironmentVariable(
            "DEEPSEEK_API_KEY");

        if (string.IsNullOrWhiteSpace(apiKey))
        {
            onError?.Invoke("DeepSeek API Key 未配置");
            yield break;
        }

        string json = JsonUtility.ToJson(request);

        yield return AIHttpClient.Post(
            config.llmUrl,
            json,
            "Bearer " + apiKey,
            result =>
            {
                LLMResponse response;

                try
                {
                    response = JsonUtility.FromJson<LLMResponse>(result);
                }
                catch (Exception e)
                {
                    onError?.Invoke("JSON解析失败：" + e.Message);
                    return;
                }

                if (response?.choices == null ||
                    response.choices.Length == 0 ||
                    response.choices[0]?.message == null)
                {
                    onError?.Invoke("AI返回数据异常");
                    return;
                }

                string reply = response.choices[0].message.content;

                onSuccess?.Invoke(reply);
            },
            onError
        );
    }
}