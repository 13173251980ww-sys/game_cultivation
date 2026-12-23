using Features.Battle.ECS.Bootstrap;
using Features.Battle.ECS.Components;
using UnityEngine;

namespace Features.Battle.Player
{
    // 移动状态机始终负责位移，战斗状态机只在瞄准和攻击期间接管朝向。
    public sealed class PlayerCombatStateMachine
    {
        private abstract class State
        {
            public virtual void Update(PlayerCombatStateMachine combat) { }
            public virtual void LateUpdate(PlayerCombatStateMachine combat, float dt) { }
        }

        private sealed class ReadyState : State
        {
            public override void Update(PlayerCombatStateMachine c)
            {
                if (c.pressed) c.StartAiming();
            }
        }

        private sealed class AimState : State
        {
            public override void Update(PlayerCombatStateMachine c)
            {
                if (!c.pressed)
                {
                    c.current = c.remaining > 0f ? c.cooldown : c.ready;
                    return;
                }
                if (c.remaining > 0f) return;
                // 仅在玩家开火且未指定方向时查询最近目标，每发最多锁定一次。
                if (c.direction == Vector3.zero)
                {
                    c.tracking = c.enemies.TryFindTarget(c.player.transform.position, out c.target);
                    if (!c.tracking) return;
                }

                c.current = c.attack;
                c.weapon.Begin();
                c.remaining = c.weapon.AttackInterval;
                c.windup = 0.1f;
                c.soundDelay = 0.056f;
            }
        }

        private sealed class AttackState : State
        {
            // 前摇期间松开仍完成这一发，拖动则改用玩家指定的方向。
            public override void LateUpdate(PlayerCombatStateMachine c, float dt)
            {
                if (c.soundDelay > 0f)
                {
                    c.soundDelay -= dt;
                    if (c.soundDelay <= 0f) c.effects.PlayFire();
                }
                c.windup -= dt;
                if (c.windup > 0f) return;
                if (c.weapon.TryCreateShot(out var shot)) c.Submit(shot);
                c.current = c.cooldown;
                c.player.Aiming = c.pressed;
            }
        }

        private sealed class CooldownState : State
        {
            public override void Update(PlayerCombatStateMachine c)
            {
                if (c.pressed) c.StartAiming();
                else if (c.remaining <= 0f) c.current = c.ready;
            }
        }

        private readonly ReadyState ready = new ReadyState();
        private readonly AimState aim = new AimState();
        private readonly AttackState attack = new AttackState();
        private readonly CooldownState cooldown = new CooldownState();
        private readonly PlayerController player;
        private readonly PlayerFanAttack weapon;
        private readonly EnemyBootstrap enemies;
        private readonly BattleEffects effects;
        private State current;
        private bool pressed, tracking;
        private Vector3 direction, target, facing;
        private float remaining, windup, soundDelay;

        public float Cooldown => Mathf.Clamp01(remaining / weapon.AttackInterval);
        public event System.Action<FanAttack> Fired;

        private void Submit(FanAttack shot)
        {
            enemies.Shots.Add(shot);
            Fired?.Invoke(shot);
        }

        public PlayerCombatStateMachine(PlayerController player, PlayerFanAttack weapon,
            EnemyBootstrap enemies, BattleEffects effects)
        {
            this.player = player;
            this.weapon = weapon;
            this.enemies = enemies;
            this.effects = effects;
            current = ready;
        }

        public void Reset()
        {
            current = ready;
            player.Aiming = tracking = pressed = false;
            remaining = windup = soundDelay = 0f;
            direction = target = facing = Vector3.zero;
            weapon.ResetAttack();
        }

        private void StartAiming()
        {
            current = aim;
            aim.Update(this); // 点按也能在当帧触发，不要求下一帧仍按住。
        }

        public void Update(bool fire, Vector3 inputDirection, float dt)
        {
            remaining = Mathf.Max(0f, remaining - dt);
            pressed = fire;
            direction = inputDirection;
            if (direction != Vector3.zero)
            {
                tracking = false;
                facing = direction;
            }
            current.Update(this);
            player.Aiming = current == aim || current == attack;
        }

        // Animator 更新完枪口位置后再校正朝向、生成 ECS 攻击数据。
        public void LateUpdate(float dt)
        {
            if (player.Aiming)
            {
                if (tracking) facing = target - player.transform.position;
                weapon.Face(facing);
                if (tracking && weapon.TryGetAim(out var muzzle, out _))
                    weapon.Face(target - muzzle);
            }
            current.LateUpdate(this, dt);
        }
    }
}
