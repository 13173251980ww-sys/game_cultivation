using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Cultivation.UI
{
    /// <summary>让竖屏 UI 在普通 Canvas、已缩放 Canvas 和预制体预览中使用同一套设计坐标。</summary>
    [ExecuteAlways, DisallowMultipleComponent, RequireComponent(typeof(RectTransform))]
    public sealed class PanelLayout : UIBehaviour, ILayoutSelfController
    {
        private const float DesignWidth = 1080f;
        private const float DesignHeight = 1920f;

        private RectTransform content;
        private DrivenRectTransformTracker tracker;
        private bool fitting;

        protected override void OnEnable()
        {
            base.OnEnable();
            content = (RectTransform)transform;
            tracker.Add(this, content, DrivenTransformProperties.SizeDelta | DrivenTransformProperties.Scale);
            Fit();
        }

        protected override void OnDisable()
        {
            tracker.Clear();
            base.OnDisable();
        }

        protected override void OnRectTransformDimensionsChange() => Fit();
        protected override void OnTransformParentChanged() => Fit();

        public void SetLayoutHorizontal() => Fit();
        public void SetLayoutVertical() => Fit();

        private void Fit()
        {
            if (fitting || !isActiveAndEnabled || content == null || !(content.parent is RectTransform parent))
                return;

            // 使用父节点的本地尺寸，避免 CanvasScaler 已生效时重复缩放。
            Vector2 size = parent.rect.size;
            float scale = Mathf.Min(size.x / DesignWidth, size.y / DesignHeight);
            if (scale <= 0f)
                return;

            fitting = true;
            try
            {
                // 双向拉伸确保父画布调整时会收到尺寸回调。
                Vector2 bounds = size / scale - size;
                Vector3 zoom = new Vector3(scale, scale, 1f);
                if (content.sizeDelta != bounds)
                    content.sizeDelta = bounds;
                if (content.localScale != zoom)
                    content.localScale = zoom;
            }
            finally
            {
                fitting = false;
            }
        }
    }
}
