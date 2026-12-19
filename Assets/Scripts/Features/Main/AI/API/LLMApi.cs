using System;
using System.Collections;
using UnityEngine;

public static class LLMApi
{
    internal static IEnumerator Chat(AIConfig config, DialogueRequest request, Action<AIResponse> onSuccess)
    {
        return Send(config.dialogueUrl, request, choice =>
        {
            if (AIResponse.TryRead(choice, out var reply, out var error)) onSuccess(reply);
            else error.Show();
        });
    }

    internal static IEnumerator WriteDiary(AIConfig config, DiaryRequest request, Action<string> onSuccess)
    {
        return Send(config.llmUrl, request, choice =>
        {
            var message = choice.message;
            if (string.IsNullOrWhiteSpace(message.content))
            {
                (string.IsNullOrWhiteSpace(message.role) ? UIError.ReplyInvalid : UIError.ReplyEmpty).Show();
                return;
            }
            onSuccess(message.content);
        });
    }

    private static IEnumerator Send(string url, LLMRequest request, Action<LLMResponse.Choice> onSuccess)
    {
        string apiKey = AIKeyProvider.Read("DEEPSEEK_API_KEY");

        if (string.IsNullOrWhiteSpace(apiKey))
        {
            UIError.DeepSeekKeyMissing.Show();
            yield break;
        }

        string json = JsonUtility.ToJson(request);

        yield return AIHttpClient.Post(
            url,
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
                    response.choices.Length != 1 ||
                    response.choices[0]?.message == null)
                {
                    UIError.ReplyInvalid.Show();
                    return;
                }

                onSuccess(response.choices[0]);
            },
            UIError.ChatFailed);
    }
}
