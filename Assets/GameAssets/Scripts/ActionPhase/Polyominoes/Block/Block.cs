using System;
using DG.Tweening;
using UnityEngine;

namespace GameAssets.Scripts.ActionPhase
{
    public class Block : MonoBehaviour
    {
        [System.Serializable]
        public class BlockColorData : ICloneable
        {
            public Color mainColor;
            public Color glowColor;
            public Color semiGlowColor;
            public Color topColor;
            public Color bottomColor;
            public Color leftColor;
            public Color rightColor;
            public object Clone()
            {
                return this.MemberwiseClone();
            }
        }
        
        [SerializeField] private SpriteRenderer mainSpriteRenderer;
        [SerializeField] private SpriteRenderer glowSpriteRenderer;
        [SerializeField] private SpriteRenderer semiGlowSpriteRenderer;
        [SerializeField] private SpriteRenderer topSpriteRenderer;
        [SerializeField] private SpriteRenderer bottomSpriteRenderer;
        [SerializeField] private SpriteRenderer leftSpriteRenderer;
        [SerializeField] private SpriteRenderer rightSpriteRenderer;
        
        private BlockColorData _currentBlockColorData;
        private BlockColorData _highlightColorData;
        private SpriteRenderer[] _spriteRenderers;
        private Vector3 _initialScale;
        private Sequence _animationSequence;
        private Tween _scheduledHideTween;


        private void Awake()
        {
            _initialScale = transform.localScale;
            _spriteRenderers = new[]
            {
                mainSpriteRenderer, glowSpriteRenderer, semiGlowSpriteRenderer,
                topSpriteRenderer, bottomSpriteRenderer, leftSpriteRenderer, rightSpriteRenderer
            };
        }

        private void OnDestroy()
        {
            CancelAnimation();
        }

        
        public void SetUp(BlockColorData blockColorData, BlockColorData highlightColorData)
        {
            SetBlockColors(blockColorData);
            _highlightColorData = highlightColorData;
        }

        public void SetBlockColors(BlockColorData blockColorData)
        {
            if(blockColorData == null)
                return;
            
            _currentBlockColorData = blockColorData;

            UpdateBlockColors(blockColorData);
        }

        private void UpdateBlockColors(BlockColorData blockColorData)
        {
            mainSpriteRenderer.color = blockColorData.mainColor;
            glowSpriteRenderer.color = blockColorData.glowColor;
            semiGlowSpriteRenderer.color = blockColorData.semiGlowColor;
            topSpriteRenderer.color = blockColorData.topColor;
            bottomSpriteRenderer.color = blockColorData.bottomColor;
            leftSpriteRenderer.color = blockColorData.leftColor;
            rightSpriteRenderer.color = blockColorData.rightColor;
        }

        #region Highlight

        public void Highlight()
        {
            UpdateBlockColors(_highlightColorData);
        }

        public void Unhighlight()
        {
            UpdateBlockColors(_currentBlockColorData);
        }

        #endregion

        #region Animations
        
        public void DoShowAnimation(float delay = 0f)
        {
            CancelAnimation();

            var targetColors = new Color[_spriteRenderers.Length];
            for (int i = 0; i < _spriteRenderers.Length; i++)
            {
                targetColors[i] = _spriteRenderers[i].color;
                SetAlpha(_spriteRenderers[i], 0f);
            }

            transform.localScale = Vector3.zero;
            _animationSequence = DOTween.Sequence()
                .SetLink(gameObject)
                .AppendInterval(Mathf.Max(0f, delay))
                .Append(transform.DOScale(_initialScale, 0.22f).SetEase(Ease.OutBack));

            for (int i = 0; i < _spriteRenderers.Length; i++)
                _animationSequence.Join(_spriteRenderers[i].DOColor(targetColors[i], 0.18f));
        }
        
        public void DoHideAnimation(float delay = 0f)
        {
            _scheduledHideTween?.Kill();
            _scheduledHideTween = null;

            if (delay > 0f)
            {
                _scheduledHideTween = DOVirtual.DelayedCall(delay, StartHideAnimation)
                    .SetLink(gameObject);
                return;
            }

            StartHideAnimation();
        }

        private void StartHideAnimation()
        {
            _scheduledHideTween = null;
            _animationSequence?.Kill();

            _animationSequence = DOTween.Sequence()
                .SetLink(gameObject)
                .Append(transform.DOScale(_initialScale * 1.08f, 0.08f).SetEase(Ease.OutQuad));

            for (int i = 0; i < _spriteRenderers.Length; i++)
                _animationSequence.Join(_spriteRenderers[i].DOFade(0f, 0.14f));

            _animationSequence.Append(transform.DOScale(Vector3.zero, 0.14f).SetEase(Ease.InBack))
                .OnComplete(() =>
                {
                    transform.localScale = _initialScale;
                    gameObject.SetActive(false);
                });
        }

        public void CancelAnimation()
        {
            _animationSequence?.Kill();
            _animationSequence = null;
            _scheduledHideTween?.Kill();
            _scheduledHideTween = null;
        }

        private static void SetAlpha(SpriteRenderer spriteRenderer, float alpha)
        {
            Color color = spriteRenderer.color;
            color.a = alpha;
            spriteRenderer.color = color;
        }
        
        #endregion
    }
}