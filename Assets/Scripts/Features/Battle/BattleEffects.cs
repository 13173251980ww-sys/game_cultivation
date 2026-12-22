using Features.Battle.ECS.Bootstrap;
using Features.Battle.ECS.Components;
using Unity.Entities;
using UnityEngine;

namespace Features.Battle
{
    public sealed class BattleEffects : MonoBehaviour
    {
        [SerializeField] private GameObject fanArc, muzzleFlash, impact, breakShards;
        [SerializeField] private AudioClip music, fire, hit, defeat, clear;

        private AudioSource background, sounds;
        private MaterialPropertyBlock properties;
        private readonly Spark[] sparks = new Spark[24];
        private int cursor;
        private float soundDelay;
        private bool pendingHit, pendingBreak;
        private static readonly int Phase = Shader.PropertyToID("_Phase");
        private static readonly int Angle = Shader.PropertyToID("_Angle");
        private static readonly int Range = Shader.PropertyToID("_Range");

        // 只在并发数增加时创建，后续复用。画面与 ECS 使用同一个 Elapsed。
        private sealed class CardPool
        {
            private readonly GameObject prefab;
            private readonly Transform parent;
            private readonly System.Collections.Generic.List<MeshRenderer> cards = new();
            private int used;

            public CardPool(GameObject source, Transform owner)
            {
                prefab = source;
                parent = owner;
            }

            public void Draw(MaterialPropertyBlock block, Vector3 position, Quaternion rotation)
            {
                if (used == cards.Count)
                {
                    var instance = Instantiate(prefab, parent);
                    instance.GetComponent<Animator>().enabled = false;
                    cards.Add(instance.GetComponent<MeshRenderer>());
                }
                var card = cards[used++];
                card.enabled = true;
                card.transform.SetPositionAndRotation(position, rotation);
                card.SetPropertyBlock(block);
            }

            public void EndFrame()
            {
                for (int i = used; i < cards.Count; i++) cards[i].enabled = false;
                used = 0;
            }
        }

        private struct Spark
        {
            public CardPool Card;
            public Vector3 Point;
            public float Life, Duration;
        }

        private CardPool arc, flash, blue, gold;

        private void Awake()
        {
            properties = new MaterialPropertyBlock();
            arc = new CardPool(fanArc, transform);
            flash = new CardPool(muzzleFlash, transform);
            blue = new CardPool(impact, transform);
            gold = new CardPool(breakShards, transform);
            background = gameObject.AddComponent<AudioSource>();
            sounds = gameObject.AddComponent<AudioSource>();
            background.loop = true;
            background.clip = music;
            background.volume = PlayerPrefs.GetFloat("MusicVolume", .65f) * .64f;
            sounds.volume = PlayerPrefs.GetFloat("SoundVolume", .8f);
        }

        public void ResetWave()
        {
            System.Array.Clear(sparks, 0, sparks.Length);
            soundDelay = 0;
            pendingHit = pendingBreak = false;
            sounds.Stop();
            if (!background.isPlaying) background.Play();
        }

        public void Finish(bool won)
        {
            arc.EndFrame();
            flash.EndFrame();
            blue.EndFrame();
            gold.EndFrame();
            background.Stop();
            sounds.Stop();
            if (won) sounds.PlayOneShot(clear);
        }

        public void PlayFire() => sounds.PlayOneShot(fire, .78f);

        public void Render(EnemyBootstrap enemies, DynamicBuffer<HitFeedback> hits, Camera camera, float dt)
        {
            var shots = enemies.Shots;
            for (int i = 0; i < shots.Length; i++)
            {
                FanAttack shot = shots[i];
                properties.SetFloat(Angle, shot.Angle);
                properties.SetFloat(Range, shot.Range);
                properties.SetFloat(Phase, shot.Elapsed);
                arc.Draw(properties, shot.Origin, Quaternion.LookRotation(shot.Direction));
                if (shot.Elapsed < .21f)
                {
                    properties.SetFloat(Phase, shot.Elapsed / .21f);
                    flash.Draw(properties, shot.Origin, Quaternion.identity);
                }
            }

            // 万人全景由 VAT 承担逐人反馈，额外火花限制在固定数量。
            int spawned = 0;
            for (int i = 0; i < hits.Length; i++)
            {
                var evt = hits[i];
                if (evt.Fatal) pendingBreak = true;
                else pendingHit = true;
                if (spawned >= 3) continue;
                Vector3 point = (Vector3)evt.Position + Vector3.up * .95f;
                Vector3 viewport = camera.WorldToViewportPoint(point);
                if (viewport.z <= 0 || viewport.x < 0 || viewport.x > 1 || viewport.y < 0 || viewport.y > 1)
                    continue;
                sparks[cursor] = new Spark
                {
                    Card = evt.Fatal ? gold : blue, Point = point,
                    Duration = evt.Fatal ? .53f : .285f, Life = evt.Fatal ? -.14f : 0f
                };
                cursor = (cursor + 1) % sparks.Length;
                spawned++;
            }
            for (int i = 0; i < sparks.Length; i++)
            {
                ref Spark spark = ref sparks[i];
                if (spark.Life >= spark.Duration) continue;
                spark.Life += dt;
                if (spark.Life < 0) continue;
                properties.SetFloat(Phase, Mathf.Clamp01(spark.Life / spark.Duration));
                spark.Card.Draw(properties, spark.Point, Quaternion.identity);
            }

            arc.EndFrame();
            flash.EndFrame();
            blue.EndFrame();
            gold.EndFrame();
            soundDelay -= dt;
            if (soundDelay <= 0 && (pendingHit || pendingBreak))
            {
                sounds.PlayOneShot(pendingBreak ? defeat : hit, enemies.Count > 1 ? .28f : .72f);
                pendingHit = pendingBreak = false;
                soundDelay = .095f;
            }
        }
    }
}
