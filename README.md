<div align="center">

# game_cultivation · 长记忆养成手游

**一款基于 Unity 和 Live2D 的 AI 角色养成游戏。**

和牧濑红莉栖聊聊今天的事，翻看她写下的日记，解锁新的服装。走进战场，还能操控她挑战万人方阵。

[![Android v0.1.5](https://img.shields.io/badge/Android-v0.1.5-D17B30?logo=android&logoColor=white)](https://github.com/13173251980ww-sys/game_cultivation/releases/tag/v0.1.5)
![Unity 2022.3 LTS](https://img.shields.io/badge/Unity-2022.3%20LTS-272B3D?logo=unity&logoColor=white)
![Live2D Cubism](https://img.shields.io/badge/Live2D-Cubism-AC5262)
![万人同屏](https://img.shields.io/badge/万人同屏-ECS%20%2B%20VAT-087F8C)

[B 站视频](https://www.bilibili.com/video/BV14vUUzWEpz/) · [战斗系统](#1-战斗系统) · [AI 交互与角色养成系统](#2-ai-交互与角色养成系统) · [系统架构](#系统架构)

</div>

---

## 1. 战斗系统

依次挑战单挑、213 人围阵和万人方阵。使用摇杆或 WASD 移动，按 J 或点击攻击键开火。长按可边移动边连续射击，拖动攻击键调整扇形攻击方向。双指缩放可在角色近景和全阵之间切换。

- **性能优化**　采用 ECS + VAT + GPU Instancing + 对象池优化万人同屏战斗。Unity ECS 管理每名敌人的血量和动画状态，顶点动画纹理（VAT）驱动待机、受击与击破动作。GPU Instancing 将 10,000 名敌人分 20 批绘制，对象池复用伤害数字和攻击特效。
- **角色状态管理**　基于多态有限状态机（FSM）设计两套独立运行的状态机。移动状态机管理待机、移动，战斗状态机管理就绪、瞄准、攻击、冷却，共 6 种状态。瞄准和攻击期间，战斗状态机控制角色朝向，移动状态机继续处理位移。
- **战斗反馈**　每波开场显示阵型和敌人数。开火时枪口与攻击键同步闪光，蓝色火花提示命中，金色碎光标记击破。DOTween 驱动伤害数字弹出、上浮和淡出，全景下隐藏飘字以保持视野清晰。

### 万人同屏性能对比

下表取自接入全场景动效前的万人渲染测试。使用 Unity Profiler 在 Unity Editor 中分别选取优化前后各一帧，CPU 单帧耗时包含 EditorLoop。实际帧率会随设备、视角和战斗特效变化。

| 性能指标 | 优化前 | 优化后 | 降幅 |
| :--- | ---: | ---: | ---: |
| CPU 单帧耗时 | 152.78 ms | 8.64 ms | **94.34%** |
| Draw Calls | 约 10,000 | 23 | **99.77%** |
| 总内存占用 | 3.99 GB | 0.72 GB | **81.95%** |

**图 1 · 优化前的渲染与内存**

第 155 帧绘制了约 5,080 万个三角形，Draw Calls 约为 10,000 次，共 10,003 个渲染批次，总内存占用 3.99 GB。

![Unity Profiler 优化前第 155 帧的渲染统计与内存曲线](docs/performance/before-rendering.png)

**图 2 · 优化后的渲染与内存**

第 119 帧同样绘制了约 5,080 万个三角形。GPU Instancing 将 10,000 名敌人分成 20 批绘制，整帧的 Draw Calls 降至 23 次，总内存占用降至 0.72 GB。

![Unity Profiler 优化后第 119 帧的渲染统计，实例化绘制占 23 个批次中的 20 个](docs/performance/after-rendering.png)

**图 3 · 优化前的 CPU 耗时**

第 155 帧的 CPU 总耗时为 **152.78 ms**，其中游戏循环（PlayerLoop）耗时 85.69 ms，编辑器循环（EditorLoop）耗时 66.92 ms。

![Unity Profiler 优化前第 155 帧的 CPU 主线程耗时明细](docs/performance/before-cpu.png)

**图 4 · 优化后的 CPU 耗时**

第 119 帧的 CPU 总耗时为 **8.64 ms**，其中游戏循环（PlayerLoop）耗时 0.86 ms，编辑器循环（EditorLoop）耗时 7.65 ms。

![Unity Profiler 优化后第 119 帧的 CPU 主线程耗时明细](docs/performance/after-cpu.png)

## 2. AI 交互与角色养成系统

Live2D 呈现红莉栖的待机动作。实验室随设备时间切换黄昏与夜景，时钟旁显示当地天气和温度。

- **AI 对话**　基于 UnityWebRequest 封装 DeepSeek API，利用 Function Calling 与 JSON Schema 实现结构化输出。
- **提示词工程**　基于 ScriptableObject 配置角色人格、背景及语言风格，结合 Few-shot、关系阶段、时间信息及历史记忆构建动态 Prompt。
- **长短期记忆**　采用 Queue 滑动窗口维护最近 8 轮对话上下文，接入 MemNetAI 实现长期记忆提取、异步批量存储及跨会话记忆检索。每 8 轮有效对话提交一批，检索失败时仍可继续聊天。
- **多模态交互**　结合 Live2D Cubism 与 DashScope TTS 语音合成，实现中文字幕、日语配音、角色口型及情感表情联动。
- **AI 好感度系统**　将 LLM 语义判断与客户端数值结算解耦，实现 9 种互动事件分类、从「陌生」到「羁绊」的 6 阶段关系成长及服装解锁。初始可穿 3 套服装，随好感度提升解锁其余 6 套，重新进入时保留上次的穿搭。
- **AI 自主日记**　基于历史对话与角色关系阶段，每累计 8 轮有效交互异步生成角色第一人称日记。日记保存在本地，支持翻页回看和失败重试。末页有足够留白时，会绘出太阳便笺或指向落笔时间的怀表。
- **实验室光影**　启动时六枚齿轮交错转动，表盘中的时钟移到主界面左上角。白天窗边有浮尘和斜照，夜晚能看到流星。发送消息、好感上升和换装成功都会触发对应动效。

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
