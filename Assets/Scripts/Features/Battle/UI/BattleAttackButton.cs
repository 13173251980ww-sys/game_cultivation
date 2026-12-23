using UnityEngine;
using UnityEngine.EventSystems;

namespace Features.Battle.UI
{
    public sealed class BattleAttackButton : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        private int? pointer;
        private bool pressed;
        public bool Held => pointer.HasValue;
        public Vector2 Aim { get; private set; }

        public bool ReadPress()
        {
            bool result = pressed;
            pressed = false;
            return result;
        }

        public void OnPointerDown(PointerEventData data)
        {
            if (Held || data.button != PointerEventData.InputButton.Left) return;
            pointer = data.pointerId;
            pressed = true;
            Aim = Vector2.zero;
        }

        public void OnDrag(PointerEventData data)
        {
            if (data.pointerId != pointer) return;
            Vector2 delta = data.position - data.pressPosition;
            Aim = delta.sqrMagnitude > 100f ? delta.normalized : Vector2.zero;
        }

        public void OnPointerUp(PointerEventData data)
        {
            if (data.pointerId == pointer) pointer = null;
        }

        private void OnDisable() => ResetInput();

        public void ResetInput()
        {
            pointer = null;
            pressed = false;
            Aim = Vector2.zero;
        }

        private void OnApplicationFocus(bool focus)
        {
            if (!focus) ResetInput();
        }
    }
}
