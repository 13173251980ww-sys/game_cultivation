# LabDuo 角色动画

[资源总表](../BattleResources.md) · [Unity 动作采样图](../../../../../Previews/Battle/Unity_Poses.png)

在 [Battle](../Battle) 下选择带 _Battle 后缀的角色。沿用原 FBX 的近景和中景网格、UV、法线与顶点色，按头、躯干、手臂及腿脚进行分部蒙皮。每档各一个 SkinnedMeshRenderer。两档共享骨架，使用根节点上的 Animator，关闭根运动。旧的静态模型无需修改。

| 文件 | 时长 | 动作和状态 |
| --- | ---: | --- |
| [KurisuIdle.anim](KurisuIdle.anim) | 2.40 秒循环 | 持枪呼吸，头和喷射枪错开小幅起伏。默认 Idle。 |
| [KurisuMove.anim](KurisuMove.anim) | 0.65 秒循环 | 双脚交替抬起，上身与枪轻微摆动。Moving 为真时进入 Move，实际位移由外部控制。 |
| [KurisuFanAttack.anim](KurisuFanAttack.anim) | 0.50 秒 | FanAttack 触发。双手与喷射枪一起后坐、回弹。约 0.10 秒时枪口抬起，结束按 Moving 返回移动或待机。 |
| [OkabeIdle.anim](OkabeIdle.anim) | 2.40 秒循环 | 站桩呼吸、头部轻转、持手机的手臂抬落，脚底不离开原位。 |
| [OkabeHit.anim](OkabeHit.anim) | 0.40 秒 | Hit 触发。约 0.10 秒躯干后仰约 14°，手机随手收起，再回正。闪青色只在动作前段出现。 |
| [OkabeDefeat.anim](OkabeDefeat.anim) | 0.41 秒 | Defeat 触发。先受击后仰，约 0.14 秒开始金色消散，末帧保持隐藏，随后回收。 |

## 动画控制

- [Kurisu.controller](Kurisu.controller) 使用 Moving 布尔值和 FanAttack 触发器。只配一个攻击状态。在该状态约 0.10 秒时保存 Torso/Sprayer/Muzzle 的位置与局部 +Z 朝向。把朝向投影到 XZ 后再计算扇角。根节点正面和枪口方向存在夹角。
- [Okabe.controller](Okabe.controller) 使用 Hit、Defeat 两个触发器。致命一击只触发 Defeat。回收时清除两个触发器，并在复用时从 Idle 重新播放。手机挂点为 Torso/PhoneArm/Handset。
- 冈部双腿和根节点始终固定。没有追击、走跑、击飞或后退动作。近景角色可随机错开 Idle 播放进度。万人远景使用 [实例材质](../../../Effects/LabDuo/README.md) 的简化动作。
- 当前 Animator 为单层，攻击时优先播放完整开火姿势，结束后恢复移动循环。移动中开火时仍可由控制器移动根节点。正式项目如果要求连续迈步，可在上半身单独叠加攻击动画。
- 动画没有绑定依赖业务脚本的事件。发射、扣血、音效、对象回收由战斗系统按上述时点驱动。
