# LabDuo 战斗音频

[资源总表](../Models/LabDuo/BattleResources.md) · [带音轨的完整预览](../../../Previews/Battle/BattlePanel_LabDuo.mp4)

本组为原创合成音频，44.1 kHz、16 位、双声道 WAV。单次音效按 PCM 预加载，配乐按 Vorbis 流式导入，与本项目相应目录的非战斗音频设置一致。

| 文件 | 长度 | 时点 |
| --- | ---: | --- |
| [LabFanAttack](Sound/LabFanAttack.wav) | 0.428 秒 | 一次扇形普攻播放一次。枪声前留有约 44 毫秒短促起音，建议在动作开始后约 0.056 秒播放，使主音与约 0.10 秒的枪口闪光同步。 |
| [LabFanImpact](Sound/LabFanImpact.wav) | 0.375 秒 | 非致命命中，以短促的冲击和高频提示对应蓝闪。 |
| [LabTargetBreak](Sound/LabTargetBreak.wav) | 0.420 秒 | 击破命中，音高更亮，对应金色碎片。与普通命中二选一。 |
| [LabClear](Sound/LabClear.wav) | 1.720 秒 | 本波全部清空后播放一次，搭配通关文字。 |
| [LabBattle](Music/LabBattle.wav) | 16 秒循环 | 120 BPM、8 小节，无枪声和人声。使用循环 AudioSource。视频版为配合慢镜和转场的独立编排。 |

多人同时命中时，按约 60–100 毫秒窗口合并成少量提示声，优先保留击破音。镜头拉远时减少高频密度。音量和并发上限还需根据目标设备试听调整。沿用 MusicMgr 时，分别注册 Sound/LabFanAttack、Sound/LabFanImpact、Sound/LabTargetBreak、Sound/LabClear、Music/LabBattle 这些地址，再向管理器传入不含目录和扩展名的文件名。本次只交付文件和导入设置。
