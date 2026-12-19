using System.Collections;
using UnityEngine;
using UnityEngine.Networking;

public class AIAudioPlayer : SingletonMono<AIAudioPlayer>
{
    private AudioSource audioSource;
    private Coroutine playCoroutine;

    private void Awake()
    {
        audioSource = gameObject.AddComponent<AudioSource>();

        audioSource.playOnAwake = false;
        audioSource.loop = false;
        audioSource.spatialBlend = 0f;
    }

    public void Play(string url)
    {
        Stop();

        playCoroutine = StartCoroutine(DownloadAndPlay(url));
    }

    private IEnumerator DownloadAndPlay(string url)
    {
        using UnityWebRequest request =
            UnityWebRequestMultimedia.GetAudioClip(url, AudioType.WAV);

        request.timeout = 30;

        yield return request.SendWebRequest();

        playCoroutine = null;

        if (request.result != UnityWebRequest.Result.Success)
        {
            Debug.LogError("音频下载失败：" + request.error);
            yield break;
        }

        AudioClip clip = DownloadHandlerAudioClip.GetContent(request);

        if (clip == null)
        {
            Debug.LogError("音频解析失败");
            yield break;
        }

        audioSource.clip = clip;
        audioSource.Play();

        Debug.Log($"开始播放语音，时长：{clip.length:F2}秒");
    }

    public void Stop()
    {
        if (playCoroutine != null)
        {
            StopCoroutine(playCoroutine);
            playCoroutine = null;
        }

        audioSource.Stop();

        if (audioSource.clip != null)
        {
            AudioClip oldClip = audioSource.clip;
            audioSource.clip = null;
            Destroy(oldClip);
        }
    }
}