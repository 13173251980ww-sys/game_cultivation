# BattlePanel 新增界面资源

[资源总表](../../../Models/LabDuo/BattleResources.md) · [Unity 画面](../../../../../Previews/Battle/Unity_Battle.png)

保留原面板的 BattleTimer、ExitButton、MoveJoystick 和 AttackButton。以下组件只负责显示，所有 Graphic 均关闭射线检测，避免遮挡摇杆或攻击按钮。

| 组件 | 使用位置和可更新字段 |
| --- | --- |
| [LabBattleHUD](LabBattleHUD.prefab) | 挂到 BattlePanel/Layout 下，RectTransform 四向拉伸，四边偏移归零。Wave/WaveText、Wave/CountText 和 Wave/ProgressFill 分别表示波次、当前击破数和本波比例。BasicAttack/AngleText 对应扇角，Cooldown.fillAmount 控制攻击按钮外圈。 |
| [LabNameplate](LabNameplate.prefab) | 近景将头顶世界坐标转换到 Layout 局部坐标，更新 NameText 和 HealthFill.fillAmount。默认是冈部红血条，主角可改青色。 |
| [LabDamage](LabDamage.prefab) | DamageNumber 用 DOTween 驱动 DamageText 缩放、上浮和淡出，0.37 秒后归还 PoolMgr。普通命中为白色，击破为金色。近中景最多同时显示 6 个，全景关闭。 |
| [LabRoundClear](LabRoundClear.prefab) | 完成时更新 ResultText 并显示。1080 × 1920 布局可放在距屏幕顶约 360 像素处，避开计时器和主角。 |

精灵位于 [UI/Sprites/Battle](../../Sprites/Battle)。FanIcon 是唯一普攻图标，AttackCooldown 是环形冷却图，WaveFrame、Nameplate、HPBar、ClearRibbon 用于计数、名签、进度条和通关。文字沿用 InkSerifSC，计时器仍用原有 SignalTube。

原面板坐标以左上角为原点。计时器约在 x32–488、y75–223，退出在 x847–1048、y75–190，摇杆和攻击按钮中心分别为 (220, 1653) 与 (875, 1652)。竖屏战斗主要信息放在 y224–1485。新增组件以 1080 × 1920 设计，随项目 PanelLayout 缩放。连接移动、连发、时间和计数需要业务脚本。
