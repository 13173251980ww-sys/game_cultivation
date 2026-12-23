using Features.Battle.ECS.Components;
using Unity.Entities;
using UnityEngine;
using UnityEngine.UI;

namespace Features.Battle.UI
{
    public sealed class BattleHud : MonoBehaviour
    {
        [SerializeField] private GameObject hudPrefab, nameplatePrefab, resultPrefab;
        [SerializeField] private GameObject damagePrefab;
        private const int MaxNumbers = 6;
        private const float OverviewSize = 24f;
        private RectTransform damageLayer;
        private RectTransform root, heroName, enemyName, result;
        private Text timer, wave, count, resultText, title;
        private Button restart;
        private Image progress, cooldown, enemyHealth;
        private int lastSeconds = -1, lastKills = -1;
        private int total;
        private string goal;
        private Canvas canvas;
        private BattleHighlights highlights;
        public BattleAttackButton Attack { get; private set; }

        public void Bind(Transform layout, BattleSession battle)
        {
            canvas = layout.GetComponentInParent<Canvas>().rootCanvas;
            Attack = layout.Find("AttackButton").gameObject.AddComponent<BattleAttackButton>();
            timer = layout.Find("BattleTimer/TubeClock/TimeText").GetComponent<Text>();
            root = (RectTransform)Instantiate(hudPrefab, layout).transform;
            root.anchorMin = Vector2.zero;
            root.anchorMax = Vector2.one;
            root.offsetMin = root.offsetMax = Vector2.zero;
            damageLayer = new GameObject("DamageNumbers", typeof(RectTransform)).GetComponent<RectTransform>();
            damageLayer.SetParent(root, false);
            damageLayer.SetAsFirstSibling();
            damageLayer.anchorMin = Vector2.zero;
            damageLayer.anchorMax = Vector2.one;
            damageLayer.offsetMin = damageLayer.offsetMax = Vector2.zero;
            wave = root.Find("Wave/WaveText").GetComponent<Text>();
            count = root.Find("Wave/CountText").GetComponent<Text>();
            progress = root.Find("Wave/ProgressFill").GetComponent<Image>();
            cooldown = root.Find("Cooldown").GetComponent<Image>();
            root.Find("BasicAttack/AngleText").GetComponent<Text>().text = $"{battle.AttackAngle:0}°";

            heroName = (RectTransform)Instantiate(nameplatePrefab, root).transform;
            heroName.Find("NameText").GetComponent<Text>().text = "牧濑红莉栖";
            heroName.Find("HealthFill").GetComponent<Image>().color = new Color(.22f, .94f, 1f);
            enemyName = (RectTransform)Instantiate(nameplatePrefab, root).transform;
            enemyHealth = enemyName.Find("HealthFill").GetComponent<Image>();

            result = (RectTransform)Instantiate(resultPrefab, root).transform;
            result.anchorMin = result.anchorMax = new Vector2(.5f, 1f);
            result.anchoredPosition = new Vector2(0, -365);
            resultText = result.Find("ResultText").GetComponent<Text>();
            title = result.Find("Title").GetComponent<Text>();
            var frame = Instantiate(root.Find("Wave/Frame").GetComponent<Image>(), root);
            frame.name = "RestartBattle";
            frame.rectTransform.anchorMin = frame.rectTransform.anchorMax = Vector2.one;
            frame.rectTransform.anchoredPosition = new Vector2(-133, -258);
            frame.rectTransform.sizeDelta = new Vector2(191, 84);
            frame.raycastTarget = true;
            restart = frame.gameObject.AddComponent<Button>();
            restart.targetGraphic = frame;
            restart.onClick.AddListener(battle.Restart);
            var label = Instantiate(wave, frame.transform);
            label.rectTransform.anchoredPosition = Vector2.zero;
            label.rectTransform.sizeDelta = frame.rectTransform.sizeDelta;
            label.alignment = TextAnchor.MiddleCenter;
            label.fontSize = 34;
            label.text = "再来一局";
            highlights = BattleHighlights.Install(root, (RectTransform)Attack.transform, result, wave.font);
        }

        public void Begin(int index, int size)
        {
            ClearDamage();
            total = size;
            goal = size.ToString("N0", System.Globalization.CultureInfo.InvariantCulture);
            lastKills = -1;
            wave.text = $"第 {index} 波";
            highlights.Begin(index, goal);
            result.gameObject.SetActive(false);
            heroName.gameObject.SetActive(index == 1);
            enemyName.gameObject.SetActive(index == 1);
            restart.gameObject.SetActive(false);
        }


        public void Fired(FanAttack shot) => highlights.Fire(shot);

        public void ShowDamage(Camera camera, DynamicBuffer<HitFeedback> hits)
        {
            var uiCamera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            highlights.Observe(camera, uiCamera, hits);
            if (camera.orthographicSize > OverviewSize)
            {
                ClearDamage();
                return;
            }

            Rect bounds = damageLayer.rect;
            for (int i = 0; i < hits.Length && damageLayer.childCount < MaxNumbers; i++)
            {
                var hit = hits[i];
                Vector3 head = (Vector3)hit.Position + Vector3.up * (total == 1 ? 1.5f : 1.95f);
                Vector3 screen = camera.WorldToScreenPoint(head);
                if (screen.z <= 0f || !camera.pixelRect.Contains(screen)) continue;
                if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(damageLayer, screen,
                        uiCamera, out Vector2 point)) continue;

                // 单挑时让开头顶名牌，围阵时避开计时器、摇杆和相邻飘字。
                if (total == 1) point.x -= 155f;
                if (point.y > bounds.yMax - 390f || point.y < bounds.yMin + 440f) continue;
                point.x = Mathf.Clamp(point.x, bounds.xMin + 80f, bounds.xMax - 80f);
                if (OverlapsNumber(point)) continue;

                var obj = PoolMgr.Instance.GetObj("Battle/LabDamage", damagePrefab);
                obj.GetComponent<DamageNumber>().Show(damageLayer, point, hit.Damage, hit.Fatal);
            }
        }

        private bool OverlapsNumber(Vector2 point)
        {
            for (int i = 0; i < damageLayer.childCount; i++)
            {
                var delta = ((RectTransform)damageLayer.GetChild(i)).anchoredPosition - point;
                if (Mathf.Abs(delta.x) < 128f && Mathf.Abs(delta.y) < 154f) return true;
            }
            return false;
        }

        public void ClearDamage()
        {
            if (!damageLayer) return;
            for (int i = damageLayer.childCount - 1; i >= 0; i--)
                PoolMgr.Instance.PushObj(damageLayer.GetChild(i).gameObject);
        }

        public void Refresh(float seconds, int defeated, float remaining)
        {
            int second = Mathf.CeilToInt(seconds);
            if (second != lastSeconds)
            {
                lastSeconds = second;
                timer.text = $"{second / 60:00}:{second % 60:00}";
            }
            if (lastKills != defeated)
            {
                lastKills = defeated;
                count.text = defeated.ToString("N0", System.Globalization.CultureInfo.InvariantCulture) + " / " + goal;
                progress.fillAmount = (float)defeated / total;
            }
            cooldown.fillAmount = 1f - remaining;
        }

        public void PlaceNames(Camera camera, Vector3 player, Vector3 enemy, float health)
        {
            highlights.Duel(player, enemy, health > 0);
            Place(heroName, camera.WorldToScreenPoint(player + Vector3.up * 2.16f));
            Place(enemyName, camera.WorldToScreenPoint(enemy + Vector3.up * 2.16f));
            enemyHealth.fillAmount = health;
            if (health <= 0f) enemyName.gameObject.SetActive(false);
        }

        private void Place(RectTransform label, Vector2 screen)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(root, screen,
                canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera, out Vector2 point);
            point.x = Mathf.Clamp(point.x, -root.rect.width / 2 + 144f, root.rect.width / 2 - 144f);
            label.anchoredPosition = point;
        }

        public void Finish(bool won)
        {
            ClearDamage();
            heroName.gameObject.SetActive(false);
            enemyName.gameObject.SetActive(false);
            result.gameObject.SetActive(true);
            highlights.Finish(won);
            title.text = won ? "全数击破" : "时间到";
            resultText.text = count.text;
            restart.gameObject.SetActive(true);
        }

        private void OnDestroy()
        {
            ClearDamage();
            if (root) Destroy(root.gameObject);
            if (Attack) Destroy(Attack);
        }
    }
}
