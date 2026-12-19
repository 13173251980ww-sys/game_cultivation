using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>只移动当前输入框所属的聊天栏或设置窗口，收起键盘后恢复。锚点位移与进场动画独立。</summary>
public sealed class KeyboardInset : MonoBehaviour
{
    private RectTransform panel;
    private Vector2 min, max;
    private float shift;
    private readonly Vector3[] corners = new Vector3[4];

    private void Awake()
    {
        panel = (RectTransform)transform;
        min = panel.anchorMin;
        max = panel.anchorMax;
    }

    private void LateUpdate()
    {
        float desired = 0;
        if (TouchScreenKeyboard.visible && EventSystem.current != null)
        {
            var selected = EventSystem.current.currentSelectedGameObject;
            if (selected != null && selected.transform.IsChildOf(panel) &&
                selected.TryGetComponent<InputField>(out var field) && field.isFocused)
            {
                float height = TouchScreenKeyboard.area.height;
                if (height <= 0) height = Screen.height * .41f;
                ((RectTransform)field.transform).GetWorldCorners(corners);
                var canvas = field.GetComponentInParent<Canvas>();
                var camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
                float bottom = RectTransformUtility.WorldToScreenPoint(camera, corners[0]).y;
                desired = Mathf.Clamp(shift + (height - bottom) / Screen.height + .02f, 0, .6f);
            }
        }
        if (shift == desired) return;
        SetShift(Mathf.MoveTowards(shift, desired, Time.unscaledDeltaTime * 3));
    }

    private void SetShift(float value)
    {
        shift = value;
        panel.anchorMin = min + Vector2.up * value;
        panel.anchorMax = max + Vector2.up * value;
    }

    private void OnDisable()
    {
        if (shift != 0) SetShift(0);
    }
}
