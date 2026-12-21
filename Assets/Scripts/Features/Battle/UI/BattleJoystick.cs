using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.Layouts;
using UnityEngine.InputSystem.OnScreen;

namespace Features.Battle.UI
{
    // 底盘接收触摸，Handle 只负责显示。虚拟左摇杆与键盘共用 Move 动作。
    public sealed class BattleJoystick : OnScreenControl, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        [SerializeField] private RectTransform handle;
        [SerializeField, InputControl(layout = "Vector2")] private string outputPath;
        protected override string controlPathInternal
        {
            get => outputPath;
            set => outputPath = value;
        }

        private int? pointer;

        public void OnPointerDown(PointerEventData data)
        {
            if (pointer.HasValue || data.button != PointerEventData.InputButton.Left) return;
            pointer = data.pointerId;
            OnDrag(data);
        }

        public void OnDrag(PointerEventData data)
        {
            if (pointer != data.pointerId) return;
            var pad = (RectTransform)transform;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(pad, data.position,
                    data.pressEventCamera, out Vector2 point)) return;

            float radius = Mathf.Max(1f, (pad.rect.width - handle.rect.width) * 0.5f);
            Vector2 value = Vector2.ClampMagnitude((point - pad.rect.center) / radius, 1f);
            handle.anchoredPosition = value * radius;
            SendValueToControl(value);
        }

        public void OnPointerUp(PointerEventData data)
        {
            if (pointer == data.pointerId) Release();
        }

        private void Release()
        {
            if (!pointer.HasValue) return;
            pointer = null;
            if (handle) handle.anchoredPosition = Vector2.zero;
            SendValueToControl(Vector2.zero);
        }

        private void OnApplicationFocus(bool focused)
        {
            if (!focused) Release();
        }

        protected override void OnDisable()
        {
            Release();
            base.OnDisable();
        }
    }
}
