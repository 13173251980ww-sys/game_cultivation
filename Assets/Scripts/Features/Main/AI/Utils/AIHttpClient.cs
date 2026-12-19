using System;
using System.Collections;
using System.Text;
using UnityEngine.Networking;

public static class AIHttpClient
{
    public static IEnumerator Post(
        string url,
        string json,
        string authorization,
        Action<string> onSuccess,
        UIError requestFailure,
        int timeoutSeconds = 60)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var endpoint) ||
            (endpoint.Scheme != Uri.UriSchemeHttps && endpoint.Scheme != Uri.UriSchemeHttp))
        {
            requestFailure.Show();
            yield break;
        }

        using UnityWebRequest request = new UnityWebRequest(url, "POST");

        request.uploadHandler = new UploadHandlerRaw(
            Encoding.UTF8.GetBytes(json));

        request.downloadHandler = new DownloadHandlerBuffer();

        request.SetRequestHeader("Content-Type", "application/json");
        request.SetRequestHeader("Authorization", authorization);

        request.timeout = timeoutSeconds;

        yield return request.SendWebRequest();

        if (request.result == UnityWebRequest.Result.Success)
        {
            onSuccess?.Invoke(request.downloadHandler.text);
        }
        else Failure(request.responseCode, requestFailure).Show();
    }

    // 不读取失败响应体。只根据 HTTP 状态和服务类型选择已登记的提示。
    internal static UIError Failure(long status, UIError fallback) => status switch
    {
        0 or 408 or 504 => UIError.NoConnection,
        429 => UIError.TooManyRequests,
        401 or 403 => fallback switch
        {
            UIError.ChatFailed => UIError.DeepSeekKeyRejected,
            UIError.VoiceFailed => UIError.DashScopeKeyRejected,
            UIError.RecallFailed or UIError.RememberFailed => UIError.MemNetKeyRejected,
            _ => fallback
        },
        _ => fallback
    };
}
