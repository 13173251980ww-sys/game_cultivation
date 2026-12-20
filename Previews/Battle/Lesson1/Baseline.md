# 第一课 · BattleScene 空场与地台基线

**2026-12-20，Windows 编辑器 Play 模式。** 用 [BattleScene](../../../Assets/ArtRes/Scenes/BattleScene.unity) 的同一台相机，A 关闭地台，B 只打开 [LabPlatform](../../../Assets/ArtRes/Effects/LabDuo/LabPlatform.prefab)。场景中没有角色、HUD、攻击或伤害逻辑。B 组可作为第二课增加实例前的比较起点。

**主要结论**　地台每帧增加 1 个批次、1 次 SetPass、1 次绘制、2 个三角面和 4 个顶点。B 组的 720 帧均有一次 GPU `Render.Mesh`，三段的中位数均为 **0.066 ms**。A 组没有这条事件。两组正式样本的每帧托管分配均为 0 B。

[汇总 CSV](Summary.csv) · [Profiler 逐帧数据](ProfilerFrames.csv) · [Game Stats 同期采样](GameStats.csv)

## 耗时

单位为毫秒。P50 为中位数，P95 为按耗时升序排列后第 684 个值，每组共 720 个样本。

| 统计项 | A 空场 P50 | A 空场 P95 | B 地台 P50 | B 地台 P95 |
| --- | ---: | ---: | ---: | ---: |
| CPU 主线程整帧，含编辑器 | 3.845 | 4.556 | 3.988 | 4.718 |
| CPU 主线程 PlayerLoop | 0.359 | 0.469 | 0.396 | 0.498 |
| CPU 主线程 EditorLoop | 3.356 | 3.981 | 3.457 | 4.110 |
| CPU 主线程 Camera.Render | 0.144 | 0.193 | 0.181 | 0.231 |
| 渲染线程整帧跨度，含等待 | 3.834 | 4.605 | 3.984 | 4.771 |
| Game Stats 渲染线程 | 0.458 | 0.619 | 0.505 | 0.707 |
| 渲染线程 Camera.Render | 0.063 | 0.087 | 0.079 | 0.108 |
| GPU 整帧 | 1.750 | 2.265 | 1.793 | 2.375 |
| GPU Camera.Render | 1.497 | 1.947 | 1.566 | 2.055 |
| GPU 不透明几何 | 0.001 | 0.001 | 0.070 | 0.070 |
| GPU 地台 Render.Mesh | — | — | 0.066 | 0.066 |

### 怎样比较

- **分析游戏 CPU 开销**时看主线程各个顶层 `PlayerLoop` 片段之和。主线程整帧还包含 `EditorLoop` 和 Profiler 等开销。渲染线程根节点跨度包含等待，可参考 Game Stats 的 `UnityStats.renderTime` 和 Profiler 的渲染线程 `Camera.Render`。三者计时范围不同。
- **分析地台绘制**时先看 GPU 的 `Camera.Render → Drawing → Render.OpaqueGeometry → RenderForwardOpaque.Render → RenderForward.RenderLoopJob → Render.Mesh`。地台是 B 组唯一启用的场景网格。整帧的 GPU 时间还受其他工作和采样波动影响，两组中位数之差不能直接当作网格绘制耗时。
- 主线程、渲染线程和 GPU 可以并行工作，父级计时也已包含子级，表格各行不能相加。Game Stats 和 Profiler 的计时边界有差异，分表保存，同一段内作分布比较。

## 渲染计数

以下计数在各组 720 帧中均保持不变。空场仍然包含编辑器环境下的基础绘制。

| 指标 | A 空场 | B 地台 | 增量 |
| --- | ---: | ---: | ---: |
| Batches | 2 | 3 | +1 |
| SetPass Calls | 4 | 5 | +1 |
| Draw Calls | 2 | 3 | +1 |
| Triangles | 8 | 10 | +2 |
| Vertices | 16 | 20 | +4 |
| GC Allocated In Frame | 0 B | 0 B | 0 B |

## 每段复测与回放

同一组测试重复三次。以下耗时为各段 P50，GC 为各段单帧最大值。点击段名可以定位到本机保留的 Unity Profiler 原始记录，也可在 Profiler 窗口通过 Load 载入。记录位于本机忽略版本控制的 `.utmp/BattleLesson1/20261220-1133/` 目录，分发文档时需另带记录。

| 段 | 采样时的帧号 | PlayerLoop | Stats 渲染线程 | GPU 整帧 | GPU 网格 | GC 最大值 / B |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| [A1](../../../.utmp/BattleLesson1/20261220-1133/A1.data) | 11378–11617 | 0.357 | 0.457 | 1.742 | — | 0 |
| [B1](../../../.utmp/BattleLesson1/20261220-1133/B1.data) | 13802–14041 | 0.410 | 0.530 | 1.908 | 0.066 | 0 |
| [B2](../../../.utmp/BattleLesson1/20261220-1133/B2.data) | 15279–15518 | 0.390 | 0.499 | 1.730 | 0.066 | 0 |
| [A2](../../../.utmp/BattleLesson1/20261220-1133/A2.data) | 16783–17022 | 0.378 | 0.485 | 1.833 | — | 0 |
| [A3](../../../.utmp/BattleLesson1/20261220-1133/A3.data) | 18308–18547 | 0.341 | 0.430 | 1.698 | — | 0 |
| [B3](../../../.utmp/BattleLesson1/20261220-1133/B3.data) | 19771–20010 | 0.383 | 0.486 | 1.729 | 0.066 | 0 |

## 复现条件与限制

- Windows 编辑器 Unity 2022.3.62f3c1，i5-13400F、RTX 5060、Direct3D 11、多线程渲染、Ultra、线性颜色空间。画质设置的 vSyncCount 为 1，targetFrameRate 为 -1。当前构建目标为 Android，本次尚未测量 Android 设备。
- 主相机实测输出 1080 × 1920，正交大小 133.333，俯角 48°，Forward，HDR 与 MSAA 均关闭。地台网格为 `PlatformBounds`，着色器为 `Battle/Lab Floor`。
- 正式测量前关闭 Deep Profile 和分配调用栈，重新加载脚本域，进入 Play 模式。开启 CPU、GPU、Rendering、Memory 采样。前两段各预热 10 秒，后续每段至少等待 6 秒，随后读取每段最近 300 帧内的第 51–290 帧，避开切换、导出和末尾 GPU 结果回传。各段使用固定数量的连续帧，属于短时编辑器基线。
- 1,440 帧均取得 GPU 计时。六个文件已分别在 Unity 中重载，按帧起始时间匹配，CPU 帧时间、GPU 帧时间、三角面和分配字节均与导出值一致。[回放校验](../../../.utmp/BattleLesson1/20261220-1133/ReplayCheck.txt)
- 独立预采样时地台组有 1 帧出现 144 B 分配，未定位到地台代码。重新加载后两组正式样本共 1,440 帧全部为 0 B。这只说明本次稳态采样期间未出现托管分配。

下一课保持 B 组不变，依次增加 1、1,000、5,000、10,000 个静态实例。对比新增批次、三角面和 GPU 绘制耗时，再单独开启 VAT 测量动画成本。
