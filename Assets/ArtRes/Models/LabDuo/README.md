# LabDuo · BattlePanel 角色资源

把 `MakiseKurisu.prefab` 或 `OkabeRintaro.prefab` 放进战斗相机能看到的 3D 场景。保留根节点缩放 (1, 1, 1)，脚底中心落在 XZ 地面，Y 为 0，正面朝本地 −Z。两位角色都是固定姿势，无骨骼动画、碰撞体和行为脚本。

| 预制体 | 高度 | Portrait 三角面 | Field 三角面 | 根节点下的挂点 |
| --- | ---: | ---: | ---: | --- |
| MakiseKurisu | 1.60 | 42,066 | 5,970 | `Muzzle` 位于喷射枪出口，局部 +Z 指向喷射方向 |
| OkabeRintaro | 1.76 | 36,006 | 5,080 | `Handset` 位于手机转轴，局部 +Z 朝向屏幕外侧 |

## 选用精度

- 根目录的静态预制体通过 LODGroup 在 Portrait 和 Field 之间切换。屏幕相对高度阈值为 0.285 和 0，受 QualitySettings.lodBias 影响。远景继续显示 Field。
- 两档网格共用 `Materials/LabFigure.mat`，材质已开启 GPU 实例化。UV0 对应彩色图集，UV1 储存表面参数，顶点色包含环境遮蔽。请保留导入法线及这三项数据。

## 万人同屏测试

打开 [BattleScene](../../Scenes/BattleScene.unity)，运行时选择 `VATInstancedRenderer`。默认使用冈部战斗版 Field 网格及配套的 VAT 位置和法线纹理，每批最多绘制 511 个实例，共提交 20 批。将 Render Mode 切换为 Empty 可停止角色绘制，保留相机和地台用于性能对照。

[BattleFormation](../../../Scripts/Features/Battle/Formation/BattleFormation.cs) 在世界原点周围生成 92 列 × 110 行站位，空出离中心最近的 120 个位置，剩余 10,000 人面向阵心。`Count` 决定最终人数，`Center Vacancies` 调整中心空地，`Spacing` 和 `Row Spacing` 分别控制列距和行距，`Block Gap` 控制每十行、十列之间的附加间隔。

## 编辑源文件

用 Blender 5.1 打开 `Source~/LabDuo.blend`。贴图已打包。两个 Ground 根节点可移动整个人物，Pivot 子节点可单独调整头部、衣服、双臂、腿脚与道具。第 03 组是摄影棚，按 F12 可渲染。展示时两人有水平偏移，Unity 预制体的根节点均已归零。模型没有商品图里的透明底座或支撑杆。

修改造型后，需重新导出对应几何。若修改用于 VAT 的 Field 网格，需同步重新烘焙动画。
