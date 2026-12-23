using Features.Battle.ECS.Bootstrap;
using Features.Battle.Player;
using Features.Battle.UI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Features.Battle
{
    [DefaultExecutionOrder(100)]
    public sealed class BattleSession : MonoBehaviour
    {
        [SerializeField] private PlayerController player;
        [SerializeField] private BattleCamera view;
        [SerializeField, Min(1)] private float timeLimit = 150f;
        private EnemyBootstrap enemies;
        private PlayerFanAttack attack;
        private BattleEffects effects;
        private BattleHud hud;
        private Animator animator;
        private InputAction fire;
        private PlayerCombatStateMachine combat;
        private bool bound;
        private float elapsed, clearedTime;

        public int Wave { get; private set; }
        public bool Finished { get; private set; }
        public float AttackAngle => attack.AttackAngle;

        public void Bind(Transform layout)
        {
            if (bound) return;
            enemies = GetComponent<EnemyBootstrap>();
            effects = GetComponent<BattleEffects>();
            hud = GetComponent<BattleHud>();
            attack = player.GetComponent<PlayerFanAttack>();
            animator = player.GetComponentInChildren<Animator>();
            fire = player.AttackAction;
            fire.Enable();
            hud.Bind(layout, this);
            bound = true;
            combat = new PlayerCombatStateMachine(player, attack, enemies, effects);
            combat.Fired += hud.Fired;
            BeginWave(1);
        }

        private void BeginWave(int number)
        {
            if (number == 1) elapsed = 0f;
            Wave = number;
            clearedTime = 0f;
            Finished = false;
            enemies.BeginWave(number);
            effects.ResetWave();
            player.enabled = true;
            player.ResetMovement();
            player.transform.position = number == 1 ? Vector3.left * 1.08f : Vector3.zero;
            player.transform.rotation = Quaternion.Euler(0f, number == 1 ? 155f : 0f, 0f);
            combat.Reset();
            view.BeginWave(number, animator.transform);
            hud.Begin(number, enemies.Count);
            hud.Refresh(timeLimit - elapsed, 0, 0f);
        }

        public void Restart()
        {
            if (!bound || !Finished) return;
            hud.Attack.ResetInput();
            BeginWave(1);
        }

        private void Update()
        {
            if (!bound || Finished) return;
            float dt = Time.deltaTime;
            elapsed += dt;
            int killed = enemies.Defeated;
            if (killed == enemies.Count)
            {
                // 不把清场动画期间的点按带入下一波，持续按住仍可连发。
                hud.Attack.ReadPress();
                clearedTime += dt;
                if (clearedTime >= enemies.Formation.AnimationDurations.Defeat)
                {
                    if (Wave == 3) Finish(true);
                    else BeginWave(Wave + 1);
                }
                return;
            }
            if (elapsed >= timeLimit)
            {
                Finish(false);
                return;
            }

            var button = hud.Attack;
            bool touch = button.ReadPress() || button.Held;
            bool shoot = touch || fire.IsPressed() || fire.WasPressedThisFrame();
            Vector2 drag = touch ? button.Aim : Vector2.zero;
            Vector3 direction = new Vector3(drag.x, 0f, drag.y / Mathf.Max(.2f, view.transform.up.z));
            combat.Update(shoot, direction, dt);
        }

        private void LateUpdate()
        {
            if (!bound || Finished) return;
            float dt = Time.deltaTime;
            if (clearedTime == 0f) combat.LateUpdate(dt);

            // 飘字和命中特效消费同一批结算结果，全部读取后再清空。
            var hits = enemies.Hits;
            hud.ShowDamage(view.Lens, hits);
            effects.Render(enemies, hits, view.Lens, dt);
            hits.Clear();
            hud.Refresh(Mathf.Max(0, timeLimit - elapsed), enemies.Defeated, combat.Cooldown);
            if (Wave == 1)
                hud.PlaceNames(view.Lens, player.transform.position, enemies.Formation.GetInstancePosition(0),
                    enemies.HealthFraction(0));
        }

        private void Finish(bool won)
        {
            Finished = true;
            player.enabled = false;
            combat.Reset();
            enemies.Shots.Clear();
            enemies.SetSpeed(0f);
            if (won)
            {
                player.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
                view.ReturnToPlayer();
            }
            effects.Finish(won);
            hud.Refresh(Mathf.Max(0, timeLimit - elapsed), enemies.Defeated, 0f);
            hud.Finish(won);
        }

        public void StopBattle()
        {
            if (!bound) return;
            bound = false;
            combat.Fired -= hud.Fired;
            hud.ClearDamage();
            player.enabled = false;
            combat.Reset();
            fire.Disable();
            enemies.SetSpeed(0f);
            effects.Finish(false);
        }

        private void OnDestroy() => fire?.Disable();
    }
}
