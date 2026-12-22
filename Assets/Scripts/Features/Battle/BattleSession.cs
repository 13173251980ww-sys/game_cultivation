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
        [SerializeField] private bool startAutomatic = true;
        private EnemyBootstrap enemies;
        private PlayerFanAttack attack;
        private BattleEffects effects;
        private BattleHud hud;
        private Animator animator;
        private InputAction fire;
        private Vector3 aim, lockedTarget;
        private bool tracking, bound, sweep, halfSpeed;
        private float elapsed, waveTime, clearedTime, soundTime;
        private int fired;

        public int Wave { get; private set; }
        public bool Automatic { get; private set; }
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
            Automatic = startAutomatic;
            BeginWave(1);
        }

        private void BeginWave(int number)
        {
            if (number == 1) elapsed = 0f;
            Wave = number;
            waveTime = clearedTime = soundTime = 0;
            fired = 0;
            Finished = tracking = halfSpeed = false;
            sweep = Automatic && number != 1;
            aim = Vector3.right;
            enemies.BeginWave(number);
            effects.ResetWave();
            player.enabled = true;
            player.AutoMove = Vector2.zero;
            player.Aiming = false;
            player.transform.position = number == 1 ? Vector3.left * 1.08f : Vector3.zero;
            player.transform.rotation = Quaternion.Euler(0f, number == 1 ? 155f : 0f, 0f);
            animator.speed = 1f;
            attack.ResetAttack();
            view.BeginWave(number, animator.transform);
            hud.Begin(number, enemies.Count, Automatic);
            hud.Refresh(timeLimit - elapsed, 0, 0f, false);
        }

        public void ToggleMode()
        {
            if (Finished)
            {
                BeginWave(1);
                return;
            }
            Automatic = !Automatic;
            sweep = false;
            player.AutoMove = Vector2.zero;
            hud.ShowMode(Automatic);
        }

        private void Update()
        {
            if (!bound || Finished) return;
            float dt = Time.deltaTime;
            elapsed += dt;
            waveTime += dt;
            int killed = enemies.Defeated;
            if (killed == enemies.Count)
            {
                player.AutoMove = Vector2.zero;
                clearedTime += dt;
                if (clearedTime >= enemies.Formation.AnimationDurations.Defeat * (halfSpeed ? 2f : 1f))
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
            bool manualFire = touch || fire.IsPressed() || fire.WasPressedThisFrame();
            if (Automatic && (player.IsManual || manualFire)) ToggleMode();

            halfSpeed = Automatic && Wave == 1 && waveTime >= 1.8f;
            animator.speed = halfSpeed ? .5f : 1f;
            enemies.SetSpeed(animator.speed);

            float delay = Wave == 1 ? 1.9f : Wave == 2 ? .22f : 2.4f;
            bool sweeping = sweep && fired < 12;
            bool shoot = manualFire || Automatic && waveTime >= delay;
            if (sweep && !sweeping && enemies.Shots.Length > 0) shoot = false;
            if (Automatic && Wave == 1 && fired >= 2 && enemies.Shots.Length > 0) shoot = false;

            // 演示输入也走正常的移动、枪口和 ECS 命中逻辑。
            if (sweeping)
            {
                Vector3 direction = Quaternion.Euler(0, -30f * fired, 0) * Vector3.right;
                if (!attack.WindingUp) aim = direction;
                Vector3 goal = -direction * (Wave == 2 ? 1.18f : 2.3f);
                Vector3 delta = goal - player.transform.position;
                player.AutoMove = Vector2.ClampMagnitude(new Vector2(delta.x, delta.z) * 5f, 1f);
            }
            else player.AutoMove = Vector2.zero;

            player.Aiming = shoot || attack.WindingUp || sweeping;
            if (touch && button.Aim != Vector2.zero)
            {
                tracking = false;
                aim = new Vector3(button.Aim.x, 0f, button.Aim.y / Mathf.Max(.2f, view.transform.up.z));
            }
            if (!shoot || !attack.Ready) return;

            tracking = !sweeping && (!touch || button.Aim == Vector2.zero);
            if (tracking && !enemies.TryFindTarget(player.transform.position, out lockedTarget)) return;
            attack.Begin();
            soundTime = .056f;
        }

        private void LateUpdate()
        {
            if (!bound || Finished) return;
            float dt = Time.deltaTime * animator.speed;
            if (player.Aiming)
            {
                if (tracking) aim = lockedTarget - player.transform.position;
                attack.Face(aim);
                if (tracking && attack.TryGetAim(out var muzzle, out _))
                    attack.Face(lockedTarget - muzzle);
            }
            if (soundTime > 0f)
            {
                soundTime -= dt;
                if (soundTime <= 0f) effects.PlayFire();
            }
            if (attack.Advance(dt, out var shot))
            {
                enemies.Shots.Add(shot);
                fired++;
            }

            // 飘字和命中特效消费同一批结算结果，全部读取后再清空。
            var hits = enemies.Hits;
            hud.ShowDamage(view.Lens, hits);
            effects.Render(enemies, hits, view.Lens, dt);
            hits.Clear();
            hud.Refresh(Mathf.Max(0, timeLimit - elapsed), enemies.Defeated, attack.Cooldown, halfSpeed);
            if (Wave == 1)
                hud.PlaceNames(view.Lens, player.transform.position, enemies.Formation.GetInstancePosition(0),
                    enemies.HealthFraction(0));
        }

        private void Finish(bool won)
        {
            Finished = true;
            player.enabled = false;
            player.AutoMove = Vector2.zero;
            animator.speed = 1f;
            attack.ResetAttack();
            enemies.Shots.Clear();
            enemies.SetSpeed(0f);
            if (won)
            {
                player.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
                view.ReturnToPlayer();
            }
            effects.Finish(won);
            hud.Refresh(Mathf.Max(0, timeLimit - elapsed), enemies.Defeated, 0f, false);
            hud.Finish(won);
        }

        public void StopBattle()
        {
            if (!bound) return;
            bound = false;
            hud.ClearDamage();
            player.enabled = false;
            fire.Disable();
            enemies.SetSpeed(0f);
            effects.Finish(false);
        }

        private void OnDestroy() => fire?.Disable();
    }
}
