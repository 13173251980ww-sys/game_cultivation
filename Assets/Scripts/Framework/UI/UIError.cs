/// <summary>可向玩家显示的错误。UI 只接受这里定义的文案，不透传服务端响应、异常或密钥。</summary>
public enum UIError
{
    AINotReady,
    ReplyPending,
    EmptyMessage,
    DeepSeekKeyMissing,
    DeepSeekKeyRejected,
    ChatFailed,
    ReplyInvalid,
    ReplyEmpty,
    ReplyTextMissing,
    InteractionInvalid,
    DashScopeKeyMissing,
    DashScopeKeyRejected,
    VoiceTextEmpty,
    VoiceIdMissing,
    VoiceFailed,
    VoiceInvalid,
    AudioUrlMissing,
    AudioDownloadFailed,
    AudioInvalid,
    MemNetKeyRejected,
    RecallFailed,
    RememberFailed,
    DiaryInvalid,
    NoConnection,
    TooManyRequests,
    SettingsUnavailable,
    SettingsSaveFailed,
    InvalidKey,
    PageLoadFailed,
    OutfitLoadFailed
}

public static class UIErrorMessages
{
    public static string Message(this UIError error) => error switch
    {
        UIError.AINotReady => "AI 尚未初始化",
        UIError.ReplyPending => "请等上一条消息回复后再发送",
        UIError.EmptyMessage => "输入内容不能为空",
        UIError.DeepSeekKeyMissing => "DeepSeek API Key 未配置",
        UIError.DeepSeekKeyRejected => "请检查 DeepSeek API Key 和访问权限",
        UIError.ChatFailed => "对话请求失败，请稍后重试",
        UIError.ReplyInvalid => "AI 回答解析失败，请重试",
        UIError.ReplyEmpty => "AI 返回内容为空",
        UIError.ReplyTextMissing => "AI 回答缺少中文内容",
        UIError.InteractionInvalid => "本轮互动信息不完整，请重新发送",
        UIError.DashScopeKeyMissing => "百炼 API Key 未配置",
        UIError.DashScopeKeyRejected => "请检查百炼 API Key 和访问权限",
        UIError.VoiceTextEmpty => "语音合成文本为空",
        UIError.VoiceIdMissing => "音色 ID 未配置",
        UIError.VoiceFailed => "语音合成失败，请检查百炼设置",
        UIError.VoiceInvalid => "语音数据解析失败",
        UIError.AudioUrlMissing => "未获取到有效的音频地址",
        UIError.AudioDownloadFailed => "语音下载失败，请检查网络",
        UIError.AudioInvalid => "无法播放这段语音",
        UIError.MemNetKeyRejected => "请检查 MemNetAi API Key 和访问权限",
        UIError.RecallFailed => "暂时无法读取长期记忆，聊天可继续",
        UIError.RememberFailed => "未能确认长期记忆已写入",
        UIError.DiaryInvalid => "日记内容无效，可在日记中重试",
        UIError.NoConnection => "网络异常或超时，请稍后重试",
        UIError.TooManyRequests => "请求过于频繁，请稍后重试",
        UIError.SettingsUnavailable => "无法读取本机设置，请解锁设备后重试",
        UIError.SettingsSaveFailed => "保存失败，请检查本机安全存储",
        UIError.InvalidKey => "密钥中不能含有空格或换行",
        UIError.PageLoadFailed => "加载失败，请重试",
        UIError.OutfitLoadFailed => "换装失败，请重试",
        _ => "操作未完成，请重试"
    };

    public static void Show(this UIError error) => UIErrorTip.Post(error);
}
