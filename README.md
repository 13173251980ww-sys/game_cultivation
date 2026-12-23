<div align="center">

# game_cultivation · 长记忆养成手游

**一款基于 Unity 和 Live2D 的 AI 角色养成游戏。**

和牧濑红莉栖聊聊今天的事，翻看她写下的日记，解锁新的服装。走进战场，还能操控她挑战万人方阵。

[![Android v0.1.3](https://img.shields.io/badge/Android-v0.1.3-D17B30?logo=android&logoColor=white)](https://github.com/13173251980ww-sys/game_cultivation/releases/tag/v0.1.3)
![Unity 2022.3 LTS](https://img.shields.io/badge/Unity-2022.3%20LTS-272B3D?logo=unity&logoColor=white)
![Live2D Cubism](https://img.shields.io/badge/Live2D-Cubism-AC5262)
![万人同屏](https://img.shields.io/badge/万人同屏-ECS%20%2B%20VAT-087F8C)

[核心功能](#核心功能) · [系统架构](#系统架构)

</div>

---

## 核心功能

| 模块 | 实现 |
| :--- | :--- |
| **实验室主界面** | Live2D 呈现红莉栖的待机动作。实验室随设备时间切换黄昏与夜景，时钟旁显示当地天气和温度。 |
| **角色对话** | DeepSeek 结合角色设定、关系阶段和近期对话生成回复。界面显示中文字幕，DashScope 合成日语语音。 |
| **长期记忆** | 每 8 轮有效对话批量写入 MemNetAI。回复前按当前话题检索相关往事，检索失败时仍可继续聊天。 |
| **好感与衣柜** | 从「陌生」到「羁绊」共 6 个关系阶段。初始可穿 3 套服装，随好感度提升解锁其余 6 套，重新进入时保留上次的穿搭。 |
| **角色日记** | 每 8 轮有效对话触发一次写作，红莉栖用第一人称记录这段交流。日记保存在本地，支持翻页回看和失败重试。 |
| **三波战斗** | 依次挑战单挑、213 人围阵和万人方阵。默认自动战斗，拖动摇杆可接管移动，长按攻击键连续开火，拖动攻击键调整扇形攻击方向。 |
| **万人同屏** | Unity ECS 独立管理每名敌人的血量和动画状态。顶点动画纹理（VAT）驱动待机、受击与击破动作，GPU Instancing 将满阵的 10,000 名敌人分 20 批提交绘制。 |
| **战斗反馈** | 双指缩放可在角色近景和全阵之间切换。对象池复用伤害数字，DOTween 驱动弹出、上浮和淡出，白色显示实际伤害，金色标记击破。 |

## 系统架构

```mermaid
flowchart LR
    Client["Unity Android 客户端"]
    Lab["实验室 · Live2D"]
    Battle["战斗 · Unity ECS"]
    LLM["DeepSeek"]
    Memory["MemNetAI"]
    Voice["DashScope"]
    Save[("本地存档")]
    Renderer["VAT + GPU Instancing"]

    Client --> Lab
    Client --> Battle
    Lab <-->|对话与日记生成| LLM
    Lab <-->|记忆写入与检索| Memory
    Lab <-->|日语台词与音频| Voice
    Lab <-->|好感度、日记与穿搭| Save
    Battle -->|按敌人编号同步动画状态| Renderer
```

在主界面右上角的设置中填入自己的 DeepSeek API Key，即可聊天和生成日记。按需填写 MemNetAI API Key 开启长期记忆，填写 DashScope API Key 开启日语语音，也可以指定 Voice ID。

欢迎在 [Issues](https://github.com/13173251980ww-sys/game_cultivation/issues) 反馈安装、角色互动和战斗体验。
