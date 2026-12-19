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
        Action<string> onError,
        int timeoutSeconds = 60)
    {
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
        else
        {
            onError?.Invoke(
                $"{request.responseCode} {request.error}\n" +
                request.downloadHandler.text);
        }
    }
}
