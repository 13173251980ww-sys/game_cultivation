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
        [SerializeField, Min(0.01f)] private float response = 9f;

        private Camera lens;
        private float zoom;
        private float pitch;
        private float pinchDistance;
        private int firstId, secondId;
        private int wave;
        private bool returning;
        private Transform model;
        public Camera Lens => lens;

        public void BeginWave(int index, Transform actor)
        {
            model = actor;
            lens = GetComponent<Camera>();
            wave = index;
            returning = false;
            zoom = index == 3 ? 1f : 0f;
            aimRing.gameObject.SetActive(index != 1);
            if (index == 1) Frame(1f);
        }

        public void ReturnToPlayer()
        {
            returning = true;
            aimRing.gameObject.SetActive(false);
        }

        private void LateUpdate()
        {
            if (wave == 0) return;
            if (!returning)
            {
                var keyboard = Keyboard.current;
                if (keyboard != null && keyboard.spaceKey.wasPressedThisFrame)
                    zoom = zoom < 0.5f ? 1f : 0f;
                float scroll = Mouse.current?.scroll.ReadValue().y ?? 0f;
                if (scroll != 0f) zoom -= Mathf.Sign(scroll) * 0.1f;
                zoom = Mathf.Clamp01(zoom + Pinch());
            }
            Frame(1f - Mathf.Exp(-response * Time.deltaTime * (returning ? 0.52f : 1f)));
        }

        private void Frame(float blend)
        {
            Vector2 half = formation.HalfExtents;
            float overview = Mathf.Max((half.x + 2f) / lens.aspect, (half.y * 0.8f + 2f) / 0.56f);
            float close = wave == 1 ? Mathf.Max(3f, 1.65f / lens.aspect) : 7.8f;
            float size = Mathf.Lerp(close, Mathf.Max(close, overview), zoom);
            if (returning) size = 3.8f;
            pitch = Mathf.Lerp(pitch, returning ? 18f : wave == 1 ? 16f : 53f, blend);
            lens.orthographicSize = Mathf.Lerp(lens.orthographicSize, size, blend);
            transform.rotation = Quaternion.Euler(pitch, 0f, 0f);

            float t = wave == 3 ? Mathf.InverseLerp(close, overview, lens.orthographicSize) : 0f;
            model.localScale = Vector3.one * Mathf.Lerp(1f, 3.3f, t);
            aimRing.localScale = Vector3.one * Mathf.Lerp(1.7f, 9f, t);
            Vector3 center = wave == 1 ? new Vector3(0f, 0.86f, 0f)
                : Vector3.Lerp(target.position + Vector3.up, Vector3.zero, zoom);
            if (returning) center = target.position + Vector3.up * 0.9f;
            transform.position = center - transform.forward * 260f;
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
