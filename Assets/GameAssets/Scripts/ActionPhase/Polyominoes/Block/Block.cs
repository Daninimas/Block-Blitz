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
            [Tooltip("Relief drawn over the block. If it is empty, the block keeps the motif it already has")]
            public Sprite motifSprite;
            public object Clone()
            {
                return this.MemberwiseClone();
            }
        }
        
        [System.Serializable]
        public class BlockAnimationData
        {
            [Header("Place (snap to the cell and punch)")]
            public float placeSnapDuration = 0.08f;
            public float placePunchStrength = 0.14f;
            public float placePunchDuration = 0.22f;
            
            [Header("Show")]
            public float showScaleDuration = 0.22f;
            public float showFadeDuration = 0.18f;
            
            [Header("Hide")]
            public float hidePopScale = 1.08f;
            public float hidePopDuration = 0.08f;
            public float hideFadeDuration = 0.14f;
            public float hideShrinkDuration = 0.14f;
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
        private BlockAnimationData _animationData = new BlockAnimationData();
        private SpriteRenderer[] _spriteRenderers;
        private Vector3 _initialScale;
        private Vector3 _initialLocalPosition;
        private Sequence _animationSequence;
        private Tween _scheduledHideTween;
        
        /// <summary>
        /// True while the hide animation is waiting for its delay or playing
        /// </summary>
        public bool IsHiding { get; private set; }


        private void Awake()
        {
            _initialScale = transform.localScale;
            _initialLocalPosition = transform.localPosition;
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

        
        public void SetUp(BlockColorData blockColorData, BlockColorData highlightColorData, 
            BlockAnimationData animationData = null)
        {
            if (animationData != null)
                _animationData = animationData;
            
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
            
            // The highlighted colors don't have a motif, so the block keeps its own
            if (blockColorData.motifSprite != null)
                semiGlowSpriteRenderer.sprite = blockColorData.motifSprite;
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
        
        /// <summary>
        /// Shows the block from the first frame in the position where the polyomino was dropped, moves it to its cell 
        /// and then does a punch
        /// </summary>
        /// <param name="onSnapFinished">Called when the block reaches its cell, or if the animation is cancelled.
        /// It can be called more than once</param>
        public void DoPlaceAnimation(Vector3 worldOffset, float punchDelay = 0f, Action onSnapFinished = null)
        {
            CancelAnimation();
            
            transform.localScale = _initialScale;
            transform.position += worldOffset;

            _animationSequence = DOTween.Sequence()
                .SetLink(gameObject)
                .Append(transform.DOLocalMove(_initialLocalPosition, _animationData.placeSnapDuration)
                    .SetEase(Ease.OutQuad))
                .Insert(Mathf.Max(0f, punchDelay), transform.DOPunchScale(
                    _initialScale * _animationData.placePunchStrength, _animationData.placePunchDuration, 4, 0.5f))
                .InsertCallback(_animationData.placeSnapDuration, () => onSnapFinished?.Invoke())
                .OnKill(() => onSnapFinished?.Invoke());
        }
        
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
                .Append(transform.DOScale(_initialScale, _animationData.showScaleDuration).SetEase(Ease.OutBack));

            for (int i = 0; i < _spriteRenderers.Length; i++)
                _animationSequence.Join(_spriteRenderers[i].DOColor(targetColors[i], _animationData.showFadeDuration));
        }
        
        public void DoHideAnimation(float delay = 0f)
        {
            _scheduledHideTween?.Kill();
            _scheduledHideTween = null;
            IsHiding = true;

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
            transform.localPosition = _initialLocalPosition;

            _animationSequence = DOTween.Sequence()
                .SetLink(gameObject)
                .Append(transform.DOScale(_initialScale * _animationData.hidePopScale, 
                    _animationData.hidePopDuration).SetEase(Ease.OutQuad));

            for (int i = 0; i < _spriteRenderers.Length; i++)
                _animationSequence.Join(_spriteRenderers[i].DOFade(0f, _animationData.hideFadeDuration));

            _animationSequence.Append(transform.DOScale(Vector3.zero, _animationData.hideShrinkDuration)
                    .SetEase(Ease.InBack))
                .OnComplete(() =>
                {
                    IsHiding = false;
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
            
            IsHiding = false;
            transform.localPosition = _initialLocalPosition;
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