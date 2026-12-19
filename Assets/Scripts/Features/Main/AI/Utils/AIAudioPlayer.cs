using System.Collections;
using UnityEngine;
using UnityEngine.Networking;

public class AIAudioPlayer : SingletonMono<AIAudioPlayer>
{
    private AudioSource audioSource;
    private Coroutine playCoroutine;
    private readonly float[] samples = new float[256];
    internal static bool Speaking { get; private set; }
    internal static float MouthOpen { get; private set; }

    private void Update()
    {
        Speaking = audioSource.isPlaying;
        if (!Speaking)
        {
            MouthOpen = 0;
            return;
        }
        audioSource.GetOutputData(samples, 0);
        float sum = 0;
        foreach (float sample in samples) sum += sample * sample;
        float amount = Mathf.Min(.78f, 4 * Mathf.Sqrt(sum / samples.Length));
        MouthOpen = Mathf.Lerp(MouthOpen, amount, 1 - Mathf.Exp(-25 * Time.unscaledDeltaTime));
    }

    private void OnDisable()
    {
        Speaking = false;
        MouthOpen = 0;
    }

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
            UIError.AudioDownloadFailed.Show();
            yield break;
        }

        AudioClip clip = DownloadHandlerAudioClip.GetContent(request);

        if (clip == null)
        {
            UIError.AudioInvalid.Show();
            yield break;
        }

        audioSource.clip = clip;
        audioSource.Play();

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
