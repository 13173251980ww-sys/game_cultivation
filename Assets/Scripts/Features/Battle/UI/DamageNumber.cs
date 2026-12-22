using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

namespace Features.Battle.UI
{
    public sealed class DamageNumber : MonoBehaviour
    {
        [SerializeField] private Text label;
        [SerializeField] private CanvasGroup group;
        private Sequence animationSequence;

        public void Show(RectTransform parent, Vector2 point, int damage, bool fatal)
        {
            var rect = (RectTransform)transform;
            rect.SetParent(parent, false);
            rect.localScale = Vector3.one;
            rect.localRotation = Quaternion.identity;
            rect.anchoredPosition3D = point;

            var digits = label.rectTransform;
            digits.anchoredPosition = Vector2.zero;
            digits.localScale = Vector3.one * .78f;
            label.text = $"-{damage}";
            label.color = fatal ? new Color(1f, .67f, .18f) : Color.white;
            group.alpha = 1f;

            animationSequence = DOTweenMgr.Instance.Timeline(this).SetUpdate(false);
            animationSequence.Append(digits.DOScale(1.24f, .07f).SetEase(Ease.OutQuad))
                .Append(digits.DOScale(1f, .1f).SetEase(Ease.InOutQuad))
                .Insert(0f, digits.DOAnchorPosY(96f, .37f).SetEase(Ease.OutQuad))
                .Insert(.21f, group.DOFade(0f, .16f).SetEase(Ease.InQuad))
                .OnComplete(ReturnToPool);
        }

        private void ReturnToPool()
        {
            animationSequence = null;
            PoolMgr.Instance.PushObj(gameObject);
        }

        private void OnDisable()
        {
            // 强制回收可能在同一帧重新激活，立即终止旧动画及其回收回调。
            animationSequence?.Kill(false);
            animationSequence = null;
        }
    }
}
