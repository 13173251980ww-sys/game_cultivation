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
        });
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