using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;

/// <summary>两条循环音轨与对象池短音效。保留各自的相对音量，切换面板时不重启乐曲。</summary>
public class MusicMgr : BaseMgr<MusicMgr>
{
    private sealed class Loop
    {
        public string address;
        public AudioSource source;
        public float gain;
        public Tween fade;

        public void Stop()
        {
            address = null;
            fade?.Kill();
            if (source == null) return;
            source.Stop();
            var clip = source.clip;
            source.clip = null;
            if (clip != null) ABMgr.Instance.Release(clip);
        }
    }

    private readonly Loop music = new Loop();
    private readonly Loop ambience = new Loop();
    private readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
    private readonly Dictionary<AudioSource, float> playing = new Dictionary<AudioSource, float>();
    private readonly List<AudioSource> finished = new List<AudioSource>();
    private bool paused;
    private int generation;
    public float BKMusicValue { get; private set; }
    public float SoundValue { get; private set; }

    [UnityEngine.Scripting.Preserve]
    private MusicMgr()
    {
        BKMusicValue = Mathf.Clamp01(PlayerPrefs.GetFloat("MusicVolume", .65f));
        SoundValue = Mathf.Clamp01(PlayerPrefs.GetFloat("SoundVolume", .8f));
        MonoMgr.Instance.AddUpdateEvent(RecycleFinishedSounds);
    }

    public void PlayBKMusic(string name) => PlayLoop(music, name, 1f);
    public void PlayAmbience(string name) => PlayLoop(ambience, name, .375f);

    private void PlayLoop(Loop loop, string name, float gain)
    {
        string address = "Music/" + name;
        if (loop.address == address) return;
        loop.Stop();
        loop.address = address;
        loop.gain = gain;
        ABMgr.Instance.LoadAsync<AudioClip>(address, clip =>
        {
            if (loop.address != address || (loop.source != null && loop.source.clip != null))
            {
                if (clip != null) ABMgr.Instance.Release(clip);
                return;
            }
            if (clip == null)
            {
                loop.address = null;
                return;
            }
            if (loop.source == null)
            {
                var go = new GameObject(loop == music ? "BKMusic" : "Ambience");
                Object.DontDestroyOnLoad(go);
                loop.source = go.AddComponent<AudioSource>();
                loop.source.playOnAwake = false;
                loop.source.loop = true;
            }
            loop.source.clip = clip;
            loop.source.volume = 0;
            loop.source.Play();
            if (paused) loop.source.Pause();
            loop.fade = loop.source.DOFade(BKMusicValue * gain, .28f).SetUpdate(true)
                .SetLink(loop.source.gameObject).OnKill(() => loop.fade = null);
        });
    }

    public void StopBKMusic()
    {
        music.Stop();
        ambience.Stop();
        paused = false;
    }

    public void PauseBKMusic()
    {
        paused = true;
        if (music.source != null) music.source.Pause();
        if (ambience.source != null) ambience.source.Pause();
    }

    public void ResumeBKMusic()
    {
        if (!paused) return;
        paused = false;
        if (music.source != null) music.source.UnPause();
        if (ambience.source != null) ambience.source.UnPause();
    }

    public void ChangeBKMusicValue(float value)
    {
        BKMusicValue = Mathf.Clamp01(value);
        PlayerPrefs.SetFloat("MusicVolume", BKMusicValue);
        foreach (var loop in new[] { music, ambience })
        {
            loop.fade?.Kill();
            if (loop.source != null) loop.source.volume = BKMusicValue * loop.gain;
        }
    }

    public void PreloadSounds(params string[] names)
    {
        foreach (string name in names) LoadSound(name, null);
    }

    public void PlaySound(string name, float gain = 1f, float pitch = 1f)
    {
        if (clips.TryGetValue(name, out var loaded)) PlaySound(loaded, gain, pitch);
        else LoadSound(name, clip => PlaySound(clip, gain, pitch));
    }

    // 预热常用音效，避免时钟和加载仪表的每次敲击都异步等待。
    private void LoadSound(string name, System.Action<AudioClip> ready)
    {
        if (clips.ContainsKey(name)) return;
        int request = generation;
        ABMgr.Instance.LoadAsync<AudioClip>("Sound/" + name, clip =>
        {
            if (clip == null) return;
            if (request != generation)
            {
                ABMgr.Instance.Release(clip);
                return;
            }
            if (clips.TryGetValue(name, out var cached))
            {
                ABMgr.Instance.Release(clip);
                clip = cached;
            }
            else clips.Add(name, clip);
            ready?.Invoke(clip);
        });
    }

    // 也接受来自面板的直接引用，此时资源生命周期归该面板。
    public void PlaySound(AudioClip clip, float gain = 1f, float pitch = 1f)
    {
        if (clip == null || SoundValue <= 0) return;
        var obj = PoolMgr.Instance.GetObj("Sound/soundObj");
        var source = obj.GetComponent<AudioSource>();
        source.clip = clip;
        source.pitch = pitch;
        source.volume = SoundValue * gain;
        playing.Add(source, gain);
        source.Play();
    }

    private void RecycleFinishedSounds()
    {
        if (playing.Count == 0 || AudioListener.pause) return;
        finished.Clear();
        foreach (var item in playing)
            if (item.Key == null || !item.Key.isPlaying) finished.Add(item.Key);

        foreach (var source in finished)
        {
            playing.Remove(source);
            if (source == null) continue;
            source.clip = null;
            PoolMgr.Instance.PushObj(source.gameObject);
        }
    }

    public void ChangeSoundValue(float value)
    {
        SoundValue = Mathf.Clamp01(value);
        PlayerPrefs.SetFloat("SoundVolume", SoundValue);
        foreach (var item in playing)
            if (item.Key != null) item.Key.volume = SoundValue * item.Value;
    }

    public void ReleaseSounds()
    {
        generation++;
        foreach (var item in playing)
            if (item.Key != null) item.Key.Stop();
        RecycleFinishedSounds();
        foreach (var clip in clips.Values) ABMgr.Instance.Release(clip);
        clips.Clear();
    }
}
