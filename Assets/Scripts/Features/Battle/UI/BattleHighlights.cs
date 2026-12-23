using Features.Battle.ECS.Components;
using Unity.Entities;
using UnityEngine;
using UnityEngine.UI;

namespace Features.Battle.UI
{
    /// <summary>跟随枪口与结算位置的 UI 光效。跳过画面外的命中，万人波次仍只保留固定数量的粒子簇。</summary>
    public sealed class BattleHighlights : MotifGraphic
    {
        private struct Burst
        {
            public Vector3 World;
            public float Start;
            public bool Fatal;
        }

        private readonly Burst[] bursts = new Burst[24];
        private int index, cursor;
        private float time, lastBurst, fired, ended;
        private bool won, enemyVisible;
        private Vector3 player, enemy;
        private FanAttack shot;
        private Camera lens, uiCamera;
        private RectTransform attack, result, banner;
        private CanvasGroup group;
        private Text title, subtitle;

        public static BattleHighlights Install(Transform parent, RectTransform attack, RectTransform result, Font font)
        {
            var fx = Create<BattleHighlights>(parent);
            fx.transform.SetAsFirstSibling();
            fx.attack = attack;
            fx.result = result;
            fx.banner = new GameObject("WaveBanner", typeof(RectTransform)).GetComponent<RectTransform>();
            fx.banner.SetParent(fx.transform, false);
            fx.banner.sizeDelta = new Vector2(800, 140);
            fx.group = fx.banner.gameObject.AddComponent<CanvasGroup>();
            fx.group.blocksRaycasts = false;
            fx.group.interactable = false;
            fx.title = UIAccent.Label(fx.banner, "WaveName", font, 51, new Vector2(340, 78));
            fx.title.rectTransform.anchoredPosition = Vector2.up * 19;
            fx.subtitle = UIAccent.Label(fx.banner, "WaveSize", font, 23, new Vector2(360, 38));
            fx.subtitle.rectTransform.anchoredPosition = Vector2.down * 36;
            fx.subtitle.color = Gold;
            return fx;
        }

        public void Begin(int wave, string count)
        {
            index = wave;
            time = cursor = 0;
            ended = lastBurst = fired = -10;
            for (int i = 0; i < bursts.Length; i++) bursts[i].Start = -10;
            enemyVisible = false;
            won = false;
            attack.localScale = result.localScale = Vector3.one;
            title.text = wave == 1 ? "单人对决" : wave == 2 ? "环形围阵" : "万人终局";
            subtitle.text = $"W A V E   {wave:00}   /   {count}";
            group.alpha = 0;
            banner.gameObject.SetActive(true);
            SetVerticesDirty();
        }

        public void Duel(Vector3 hero, Vector3 opponent, bool alive)
        {
            player = hero;
            enemy = opponent;
            enemyVisible = alive;
        }

        public void Fire(FanAttack sample)
        {
            shot = sample;
            fired = time;
        }

        public void Finish(bool victory)
        {
            ended = time;
            won = victory;
            attack.localScale = Vector3.one;
            banner.gameObject.SetActive(false);
            result.localScale = Vector3.one * .78f;
            SetVerticesDirty();
        }

        public void Observe(Camera world, Camera overlay, DynamicBuffer<HitFeedback> hits)
        {
            lens = world;
            uiCamera = overlay;
            if (hits.Length == 0 || time - lastBurst < (index == 3 ? .087f : .04f)) return;
            int budget = index == 1 ? 1 : index == 2 ? 3 : 5;
            int step = Mathf.Max(1, hits.Length / 12);
            for (int i = 0; i < hits.Length && budget > 0; i += step)
            {
                var hit = hits[i];
                Vector3 worldPoint = (Vector3)hit.Position + Vector3.up * 1.04f;
                if (!Project(worldPoint, out _)) continue;
                bursts[cursor] = new Burst { World = worldPoint, Start = time, Fatal = hit.Fatal };
                cursor = (cursor + 1) % bursts.Length;
                budget--;
                lastBurst = time;
            }
        }

        private bool Project(Vector3 world, out Vector2 p)
        {
            p = default;
            if (lens == null) return false;
            var screen = lens.WorldToScreenPoint(world);
            if (screen.z <= 0 || !lens.pixelRect.Contains(screen)) return false;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform, screen, uiCamera, out p))
                return false;
            Rect r = rectTransform.rect;
            return p.y < r.yMax - 260 && p.y > r.yMin + 316;
        }

        private void Update()
        {
            if (!attack || !result || index == 0) return;
            if (ended >= 0 && time - ended >= 3.35f) return;
            time += Time.deltaTime;
            if (ended >= 0)
            {
                float t = time - ended;
                result.localScale = Vector3.one * (t > .65f ? 1 : 1 - .22f * Mathf.Exp(-8 * t) * Mathf.Cos(14 * t));
            }
            else
            {
                if (banner.gameObject.activeSelf)
                {
                    group.alpha = Envelope(time, 1.59f, .23f, .32f);
                    float offset = Mathf.Min(rectTransform.rect.height * .29f, rectTransform.rect.yMax - 369);
                    banner.anchoredPosition = Vector2.up * (offset - 22 * (1 - Ease(time / .35f)));
                    if (time >= 1.59f) banner.gameObject.SetActive(false);
                }
                float pop = Mathf.Sin(Mathf.PI * Mathf.Clamp01((time - fired) / .23f));
                attack.localScale = Vector3.one * (1 + pop * .065f);
            }
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if (index == 0 || !attack || !result) return;
            if (ended >= 0)
            {
                EndSequence(mesh, time - ended);
                return;
            }
            if (index == 1)
            {
                if (Project(player, out var hero)) Footing(mesh, hero, Ice, 1);
                if (enemyVisible && Project(enemy, out var opponent)) Footing(mesh, opponent, Amber, -1);
            }
            if (banner.gameObject.activeSelf) WaveBanner(mesh);
            Muzzle(mesh);
            for (int i = 0; i < bursts.Length; i++)
            {
                ref Burst burst = ref bursts[i];
                float age = time - burst.Start;
                if (age < .56f && Project(burst.World, out var p))
                    Scatter(mesh, p, age / .56f, burst.Fatal, i);
            }
        }

        private void WaveBanner(VertexHelper mesh)
        {
            var p = banner.anchoredPosition;
            float a = group.alpha;
            float x = 158 + 176 * Ease(time / .44f);
            Color enamel = new Color32(6, 20, 33, 255);
            // 中间保留深色底，字框两侧向外淡出。
            for (int side = -1; side <= 1; side += 2)
            {
                for (int j = 0; j < 12; j++)
                {
                    float opacity = a * .95f * (1 - Ease((j - 4) / 7f));
                    Vector2 start = p + Vector2.right * (side * j * 35);
                    mesh.Line(start, start + Vector2.right * (side * 35), 139, Fade(enamel, opacity));
                }
                for (int edge = -1; edge <= 1; edge += 2)
                {
                    var top = p + Vector2.up * (68 * edge);
                    mesh.Line(top, top + Vector2.right * (side * x), 1.7f, Fade(Gold, .79f * a));
                }
                mesh.Line(p + Vector2.right * (side * 159), p + Vector2.right * (side * x), 2, Fade(Gold, .86f * a));
                Glint(mesh, p + Vector2.right * (side * x), 21, Amber, a);
                Glint(mesh, p + Vector2.right * (side * 156), 9, Gold, a, .78f);
            }
        }

        private void Footing(VertexHelper mesh, Vector2 p, Color tint, int direction)
        {
            Vector2 radius = new Vector2(155, 39);
            Quad(mesh, Halo, p, 344, 87, new Color32(0, 8, 22, 167));
            Arc(mesh, p, radius * .92f, 0, Tau, 1.8f, Fade(tint, .48f));
            for (int i = 0; i < 3; i++)
            {
                float a = direction * time * .61f + Tau / 3 * i;
                Arc(mesh, p, radius, a, 1.69f, 2.6f, Fade(tint, .68f));
                Arc(mesh, p, radius * 1.06f, a, .24f, 4, Fade(tint, .86f));
                Glint(mesh, p + Unit(a) * radius, 9, tint, .84f);
            }
        }

        private void Muzzle(VertexHelper mesh)
        {
            float t = (time - fired) / .29f;
            Vector2 button = CenterOf(attack);
            float radius = attack.rect.width * .42f;
            for (int i = 0; i < 3; i++)
            {
                float start = time * 1.2f + i * Tau / 3;
                Arc(mesh, button, Vector2.one * radius, start, .52f, 3, Fade(Gold, .73f), true);
                Glint(mesh, button + Unit(start) * radius, 10, Amber, .83f);
            }
            if (t >= 1) return;
            Arc(mesh, button, Vector2.one * (radius * (1 + .38f * t)), 0, Tau, 5, Fade(Gold, 1 - t));
            Quad(mesh, Halo, button, 378, 378, Fade(Amber, .4f * (1 - t)));
            if (!Project(shot.Origin, out var p)) return;
            float size = index == 1 ? 1 : index == 2 ? .71f : .41f;
            float a = (1 - t) * (1 - t);
            Glint(mesh, p, size * (124 - 57 * t), Ice, a, .23f + t);
            Quad(mesh, Halo, p, 526 * size, 20 * size, Fade(Cream, a));
            Arc(mesh, p, Vector2.one * ((31 + 87 * t) * size), 0, Tau, 3, Fade(Ice, a));
        }

        private void Scatter(VertexHelper mesh, Vector2 p, float t, bool fatal, int seed)
        {
            float scale = index == 1 ? 1.17f : index == 2 ? .72f : .37f;
            Color tint = fatal ? Gold : Ice;
            float life = (1 - t) * (1 - t);
            float reach = scale * (14 + 101 * (1 - life));
            Quad(mesh, Halo, p, scale * 183, scale * 183, Fade(tint, life));
            Glint(mesh, p, scale * (74 - 45 * t), tint, life, t * .9f);
            if (index != 3) Arc(mesh, p, Vector2.one * reach, 0, Tau, 3, Fade(tint, .86f * life));
            for (int i = 0; i < (fatal ? 11 : 7); i++)
            {
                int k = i + 73 * seed;
                var dir = Unit(i * 2.4f + seed);
                Vector2 point = p + dir * (reach * (.56f + Noise(k))) + Vector2.down * (74 * scale * t * t);
                mesh.Line(point, point - dir * (34 * scale * life), 3 * scale, Fade(tint, 1 - t));
                if (i % 3 == 0) Glint(mesh, point, 14 * scale, tint, 1 - t);
            }
        }

        private void EndSequence(VertexHelper mesh, float t)
        {
            var p = CenterOf(result);
            Color tint = won ? Gold : Ice;
            float a = Envelope(t, 2.04f, .22f, .93f);
            Quad(mesh, Halo, p, 886, 231, Fade(tint, .32f * a));
            for (int i = -1; i <= 1; i += 2)
            {
                var b = p + Vector2.right * (i * (195 + 241 * Ease(t / .63f)));
                Glint(mesh, b, 37, tint, a);
                Quad(mesh, Halo, b, 306, 9, Fade(Cream, a));
            }
            if (!won) return;
            Rect r = rectTransform.rect;
            for (int i = 0; i < 90; i++)
            {
                float u = (t - .79f * Noise(i + 100)) / 2.55f;
                float fade = Envelope(u, 1, .13f, .4f);
                if (fade <= 0) continue;
                float theta = i + u * 8;
                Vector2 k = new Vector2(Mathf.Lerp(r.xMin, r.xMax, Noise(i)) + Mathf.Sin(theta) * 63,
                    p.y + 280 * Noise(i + 220) - u * r.height * (.5f + .42f * Noise(200 + i)));
                if (i % 3 == 0) Glint(mesh, k, 14, Gold, fade, theta);
                else Quad(mesh, Petal, k, 6 + 11 * Mathf.Abs(Mathf.Sin(theta)), 25, Fade(i % 4 == 0 ? Ice : Gold, fade), theta);
            }
        }
    }
}
