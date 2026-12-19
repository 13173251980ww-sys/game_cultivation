using UnityEngine;

public class AITest : MonoBehaviour
{
    [SerializeField] private AIConfig config;
    [SerializeField] private AICharacterConfig characterConfig;

    [TextArea]
    [SerializeField] private string input;

    private void Start()
    {
        AIMgr.Instance.Init(config, characterConfig);
    }

    [ContextMenu("发送消息")]
    public void TestChat()
    {
        AIMgr.Instance.Chat(input, reply =>
        {
            Debug.Log("AI回答：" + reply);
            ShowAffection();
        });
    }

    [ContextMenu("查看好感度")]
    private void ShowAffection()
    {
        if (!Application.isPlaying)
        {
            Debug.Log("请先进入运行模式。");
            return;
        }

        var affection = AIMgr.Instance.Character?.Affection;
        if (affection == null)
        {
            Debug.LogWarning("[好感度] 角色尚未初始化或未绑定配置。");
            return;
        }

        Debug.Log($"[好感度] {affection.LevelName} {affection.Value}/{affection.MaxValue}，" +
                  $"最近一次变化 {affection.LastDelta:+0;-0;0}（{affection.LastReason}），今日增加 {affection.TodayGain}/{affection.DailyLimit}\n" +
                  $"存档 {affection.SavePath}");
    }
    
    [ContextMenu("查看日记进度")]
    private void ShowDiary()
    {
        if (!Application.isPlaying)
        {
            Debug.Log("请先进入运行模式。");
            return;
        }

        var diary = AIMgr.Instance.Character?.Diary;
        if (diary == null)
        {
            Debug.LogWarning("[日记] 请检查角色是否初始化并配置了角色 ID。");
            return;
        }

        string status = diary.IsWriting ? "正在写作" : diary.CanWrite ? "等待重试" : "等待下一批对话";
        if (diary.HasUnsavedChanges) status += "，有尚未保存的内容";
        Debug.Log($"[日记] 已写 {diary.Entries.Count} 篇，待写 {diary.PendingTurns} 轮，" +
                  $"每 {DiaryService.TurnsPerEntry} 轮一篇，{status}。\n存档 {diary.SavePath}");
    }

    [ContextMenu("测试语音合成")]
    public void TestTTS()
    {
        string text = "おはようございます。今日はいい天気ですね。";

        Debug.Log("开始合成语音");

        StartCoroutine(TTSApi.Generate(
            config,
            text,
            characterConfig.voiceId,
            url =>
            {
                Debug.Log("语音合成成功，已获取音频地址");

                AIAudioPlayer.Instance.Play(url);
            },
            error =>
            {
                Debug.LogError("语音合成失败：" + error);
            }
        ));
    }
    
    [ContextMenu("停止语音")]
    public void StopVoice()
    {
        AIAudioPlayer.Instance.Stop();
    }
}
