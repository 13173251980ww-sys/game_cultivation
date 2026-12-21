using Features.Battle.VAT;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace Features.Battle
{
    [RequireComponent(typeof(Camera))]
    public sealed class BattleCamera : MonoBehaviour
    {
        [SerializeField] private Transform target;
        [SerializeField] private Transform aimRing;
        [SerializeField] private VATInstancedRenderer formation;
        [SerializeField, Min(1f)] private float closeSize = 22f;
        [SerializeField, Min(0.01f)] private float response = 9f;
        [SerializeField] private bool startInOverview;

        private Camera lens;
        private Vector3 origin;
        private Vector3 overviewRingScale;
        private float zoom;
        private float pinchDistance;
        private int firstId, secondId;

        private void Start()
        {
            lens = GetComponent<Camera>();
            origin = transform.position;
            if (aimRing) overviewRingScale = aimRing.localScale;
            zoom = startInOverview ? 1f : 0f;
            Frame(1f);
        }

        private void LateUpdate()
        {
            var keyboard = Keyboard.current;
            if (keyboard != null && keyboard.spaceKey.wasPressedThisFrame)
                zoom = zoom < 0.5f ? 1f : 0f;

            float scroll = Mouse.current?.scroll.ReadValue().y ?? 0f;
            if (scroll != 0f) zoom -= Mathf.Sign(scroll) * 0.1f;
            zoom = Mathf.Clamp01(zoom + Pinch());
            Frame(1f - Mathf.Exp(-response * Time.deltaTime));
        }

        private void Frame(float blend)
        {
            // 全景按阵列宽度及俯视投影高度取大值，给上下的战斗 UI 留白。
            Vector2 half = formation.HalfExtents;
            float overview = Mathf.Max((half.x + 4f) / lens.aspect,
                (half.y * Mathf.Abs(transform.up.z) + 4f) / 0.54f);
            overview = Mathf.Max(closeSize, overview);
            float size = closeSize * Mathf.Pow(overview / closeSize, zoom);
            lens.orthographicSize = Mathf.Lerp(lens.orthographicSize, size, blend);
            if (aimRing)
            {
                float t = Mathf.InverseLerp(closeSize, overview, lens.orthographicSize);
                aimRing.localScale = overviewRingScale * Mathf.Lerp(0.36f, 1f, t);
            }

            // 近景跟随角色，全景回到阵列中心。
            Vector3 offset = (target.position + Vector3.up * 2.5f) * (1f - zoom);
            transform.position = Vector3.Lerp(transform.position, origin + offset, blend);
        }

        private float Pinch()
        {
            // 只接受战场上的双指，避免操作摇杆或按钮时误缩放。
            var screen = Touchscreen.current;
            if (screen == null) return 0f;
            int count = 0, a = 0, b = 0;
            Vector2 first = default, second = default;
            foreach (var touch in screen.touches)
            {
                if (!touch.press.isPressed) continue;
                int id = touch.touchId.ReadValue();
                if (EventSystem.current && EventSystem.current.IsPointerOverGameObject(id)) continue;
                if (++count == 1) { a = id; first = touch.position.ReadValue(); }
                else { b = id; second = touch.position.ReadValue(); break; }
            }

            float distance = count == 2 ? Vector2.Distance(first, second) : 0f;
            float delta = 0f;
            if (distance > 1f && pinchDistance > 1f && firstId == a && secondId == b)
                delta = Mathf.Log(pinchDistance / distance) * 0.6f;
            firstId = a;
            secondId = b;
            pinchDistance = distance;
            return delta;
        }
    }
}
