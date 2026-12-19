using System;
using System.Collections;
using UnityEngine;

public static class TTSApi
{
    public static IEnumerator Generate(
        AIConfig config,
        string text,
        string voiceId,
        Action<string> onSuccess)
    {
        string apiKey = AIKeyProvider.Read("DASHSCOPE_API_KEY");

        if (string.IsNullOrWhiteSpace(apiKey))
        {
            UIError.DashScopeKeyMissing.Show();
            yield break;
        }

        if (string.IsNullOrWhiteSpace(text))
        {
            UIError.VoiceTextEmpty.Show();
            yield break;
        }

        voiceId = AIKeyProvider.VoiceOr(voiceId);
        if (string.IsNullOrWhiteSpace(voiceId))
        {
            UIError.VoiceIdMissing.Show();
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
                catch (ArgumentException)
                {
                    UIError.VoiceInvalid.Show();
                    return;
                }

                string url = response?.output?.audio?.url;

                if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) ||
                    (uri.Scheme != Uri.UriSchemeHttps && uri.Scheme != Uri.UriSchemeHttp))
                {
                    UIError.AudioUrlMissing.Show();
                    return;
                }

                // 将HTTP音频地址转换为HTTPS
                if (url.StartsWith("http://", StringComparison.OrdinalIgnoreCase))
                {
                    url = "https://" + url.Substring(7);
                }

                onSuccess?.Invoke(url);
            },
            UIError.VoiceFailed);
    }
}
