using System;
using System.Collections;
using UnityEngine;

public static class LLMApi
{
    public static IEnumerator Chat(
        AIConfig config,
        LLMRequest request,
        Action<string> onSuccess)
    {
        string apiKey = AIKeyProvider.Read("DEEPSEEK_API_KEY");

        if (string.IsNullOrWhiteSpace(apiKey))
        {
            UIError.DeepSeekKeyMissing.Show();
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
                catch (ArgumentException)
                {
                    UIError.ReplyInvalid.Show();
                    return;
                }

                if (response?.choices == null ||
                    response.choices.Length == 0 ||
                    response.choices[0]?.message == null)
                {
                    UIError.ReplyInvalid.Show();
                    return;
                }

                var message = response.choices[0].message;
                if (string.IsNullOrWhiteSpace(message.content))
                {
                    // JsonUtility 可能把 null 元素还原成字段全空的对象。
                    (string.IsNullOrWhiteSpace(message.role) ? UIError.ReplyInvalid : UIError.ReplyEmpty).Show();
                    return;
                }
                onSuccess?.Invoke(message.content);
            },
            UIError.ChatFailed);
    }
}
