# 非战斗音频

[打开本地试听台](Preview~/index.html) · 3 首配乐、6 条环境音、15 个单次音效。浏览器打开 Preview~/index.html 即可离线试听。保留三个音频目录与试听页的相对位置。

主界面先试 MainDay 搭配 MainRoom，黄昏可换成 MainDusk 搭配 NightCrickets，日记用 DiaryPiano。MainRoom 已混入蝉鸣、街道和风扇，使用分轨时请关掉这条混音。翻页、换装等有专用音效的按钮可以省略通用确认声。

所有文件均为 44.1 kHz、16 位 PCM WAV。Music 和 Ambience 在 Unity 中按 Vorbis 流式加载，可用独立的循环 AudioSource 播放。Sound 按 PCM 预加载，供单次触发。这里仅提供素材和导入设置，未注册 Addressables 或绑定面板。表中的路径是相对文件路径。

## 背景音乐 · Music/

|序号|音频文件|建议触发时机或用途|秒|来源|
|---:|---|---|---:|---|
|01|[MainDay.wav](Music/MainDay.wav)|主界面白天待机、聊天或换装时循环播放|85.333|原创|
|02|[MainDusk.wav](Music/MainDusk.wav)|主界面黄昏或夜间待机，替换白天配乐|80|原创|
|03|[DiaryPiano.wav](Music/DiaryPiano.wav)|阅读日记或回忆时循环播放|87.273|原创|

## 环境音 · Ambience/

|序号|音频文件|建议触发时机或用途|秒|来源|
|---:|---|---|---:|---|
|04|[MainRoom.wav](Ambience/MainRoom.wav)|默认房间底声，已混合蝉鸣、风扇和车流|32|蝉鸣、风扇、街道|
|05|[NightCrickets.wav](Ambience/NightCrickets.wav)|夜晚的窗外虫鸣，可替换夏日房间混音|38|虫鸣|
|06|[WindowRain.wav](Ambience/WindowRain.wav)|雨天从室内听到的雨声，可替换晴天环境音|54|露台雨、地面雨|
|07|[SummerCicadas.wav](Ambience/SummerCicadas.wav)|窗外蝉鸣分轨，单独调节夏日氛围|32|蝉鸣|
|08|[DeskFan.wav](Ambience/DeskFan.wav)|室内风扇分轨，可随风扇开关启停|8|风扇|
|09|[DistantStreet.wav](Ambience/DistantStreet.wav)|远处车流分轨，补充窗外街道背景|32|街道|

## 通用操作与聊天 · Sound/

|序号|音频文件|建议触发时机或用途|秒|来源|
|---:|---|---|---:|---|
|10|[ButtonConfirm.wav](Sound/ButtonConfirm.wav)|点击普通按钮、确认选项或进入面板|0.127|合成|
|11|[ButtonBack.wav](Sound/ButtonBack.wav)|取消操作、关闭弹窗或返回上一级|0.187|合成|
|12|[ButtonDenied.wav](Sound/ButtonDenied.wav)|条件不足或点击尚未解锁的内容|0.266|合成|
|13|[ChatSend.wav](Sound/ChatSend.wav)|玩家发出聊天消息后播放|0.257|合成|
|14|[ChatReceive.wav](Sound/ChatReceive.wav)|收到角色回复或新消息时播放|0.511|合成|

## 角色互动与衣柜 · Sound/

|序号|音频文件|建议触发时机或用途|秒|来源|
|---:|---|---|---:|---|
|15|[AffinityUp.wav](Sound/AffinityUp.wav)|互动使好感度上升时播放|1.2|合成|
|16|[CharacterTouch.wav](Sound/CharacterTouch.wav)|轻触主界面角色时的即时反馈|0.49|合成|
|17|[Heartbeat.wav](Sound/Heartbeat.wav)|亲密互动或情绪变化时的双拍心跳|1.15|合成|
|18|[GreetingChime.wav](Sound/GreetingChime.wav)|首次登录、签到或特殊问候的纯音乐提示|0.885|合成|
|19|[Unlock.wav](Sound/Unlock.wav)|成功解锁服装、日记或其他内容|1.243|合成|
|20|[WardrobeChange.wav](Sound/WardrobeChange.wav)|确认换装时的衣料摩擦声|0.71|衣料|

## 日记操作 · Sound/

|序号|音频文件|建议触发时机或用途|秒|来源|
|---:|---|---|---:|---|
|21|[DiaryOpen.wav](Sound/DiaryOpen.wav)|进入日记时展开书封|0.95|书本|
|22|[DiaryPageNext.wav](Sound/DiaryPageNext.wav)|翻至下一页|0.75|书本|
|23|[DiaryPagePrev.wav](Sound/DiaryPagePrev.wav)|翻回上一页|0.697|书本|
|24|[DiaryClose.wav](Sound/DiaryClose.wav)|退出日记时合上书封|0.79|书本|

## 录音来源

用作音效与环境底声的以下录音，在来源页上均标为 [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/)。本项目对所选片段做了剪辑、去杂声、均衡、响度调整或循环衔接。部分素材叠加混音。下列链接指向作者的录音说明页。

|录音|作者|原录音与编号|
|---|---|---|
|书本|Vrymaa|[Book – Open, close, flipping pages · 734547](https://freesound.org/people/Vrymaa/sounds/734547/)|
|衣料|Joseph SARDIN|[Synthetic Coat Rubbed · 1104](https://bigsoundbank.com/manteau-synthetique-frotte-s1104.html)|
|蝉鸣|gaijinbuzz|[Cicadas in Japanese Park · 670520](https://freesound.org/people/gaijinbuzz/sounds/670520/)|
|街道|soundofsong|[Traffic ambience at night · 640635](https://freesound.org/people/soundofsong/sounds/640635/)|
|虫鸣|OwlStorm|[Night Crickets Ambience on Rural Property · 320145](https://freesound.org/people/OwlStorm/sounds/320145/)|
|风扇|Joseph SARDIN|[Electric fan #1 · 0078](https://bigsoundbank.com/electric-fan-1-s0078.html)|
|露台雨|Joseph SARDIN|[Summer Rain on Terrace · 1019](https://bigsoundbank.com/summer-rain-on-terrace-s1019.html)|
|地面雨|Joseph SARDIN|[Rain on concrete · 1289](https://bigsoundbank.com/rain-on-concrete-s1289.html)|

三首配乐为本项目新编的器乐曲，使用本机 AI Music Studio 的钢琴、吉他、鼓组和合成器渲染。其余标有“合成”的提示音由振荡器、滤波噪声和延迟等生成。未使用《命运石之门》原声、游戏录音或角色语音。CC0 标记仅指上表的录音。
