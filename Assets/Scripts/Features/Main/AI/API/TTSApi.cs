using System;
using System.Collections;
using UnityEngine;

public static class TTSApi
{
    public static IEnumerator Generate(
        AIConfig config,
        string text,
        string voiceId,
        Action<string> onSuccess,
        Action<string> onError)
    {
        string apiKey = Environment.GetEnvironmentVariable(
            "DASHSCOPE_API_KEY");

        if (string.IsNullOrWhiteSpace(apiKey))
        {
            onError?.Invoke("百炼 API Key 未配置");
            yield break;
        }

        if (string.IsNullOrWhiteSpace(text))
        {
            onError?.Invoke("语音合成文本为空");
            yield break;
        }

        if (string.IsNullOrWhiteSpace(voiceId))
        {
            onError?.Invoke("音色ID为空");
            yield break;
        }

        TTSRequest request = new TTSRequest
        {
            model = config.ttsModel
        };

        request.input.text = text;
        request.input.voice = voiceId;

        string json = JsonUtility.ToJson(request);

        yield return AIHttpClient.Post(
            config.ttsUrl,
            json,
            "Bearer " + apiKey,
            result =>
            {
                TTSResponse response;

                try
                {
                    response = JsonUtility.FromJson<TTSResponse>(result);
                }
                catch (Exception e)
                {
                    onError?.Invoke("语音数据解析失败：" + e.Message);
                    return;
                }

                string url = response?.output?.audio?.url;

                if (string.IsNullOrWhiteSpace(url))
                {
                    onError?.Invoke("未获取到音频地址");
                    return;
                }

                // 将HTTP音频地址转换为HTTPS
                if (url.StartsWith("http://", StringComparison.OrdinalIgnoreCase))
                {
                    url = "https://" + url.Substring(7);
                }

                onSuccess?.Invoke(url);
            },
            onError);
    }
}