using GameAssets.Scripts.Managers.Audio;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

namespace GameAssets.Scripts.ActionPhase.Score
{
    public class ScoreView : MonoBehaviour
    {
        [SerializeField] private TMPro.TextMeshProUGUI scoreText;
        [SerializeField] private TMPro.TextMeshProUGUI hiScoreText;
        
        [Space(10)]
        [Header("Added score label configuration")]
        [SerializeField] public GameObject addedScoreLabel;
        [SerializeField] public TMPro.TextMeshProUGUI addedScoreText;
        
        [Space(10)]
        [Header("New record message")]
        [SerializeField] public GameObject newRecordScreenMessage;
        [SerializeField] public GameObject newRecordLabel;

        private CanvasGroup _addedScoreCanvasGroup;
        private RectTransform _addedScoreRectTransform;
        private Vector2 _addedScoreInitialPosition;
        private Vector3 _addedScoreInitialScale;
        private Vector3 _newRecordLabelInitialScale;
        private int _displayedScore;
        private Tween _scoreTween;
        private Sequence _addedScoreSequence;
        private Tween _recordScaleTween;


        public void SetUp(int currentScore, int lastHiScore)
        {
            KillAnimations();
            _displayedScore = currentScore;
            scoreText.transform.localScale = Vector3.one;
            _addedScoreRectTransform = addedScoreLabel.GetComponent<RectTransform>();
            _addedScoreCanvasGroup = addedScoreLabel.GetComponent<CanvasGroup>();
            _addedScoreInitialPosition = _addedScoreRectTransform.anchoredPosition;
            _addedScoreInitialScale = _addedScoreRectTransform.localScale;
            _addedScoreCanvasGroup.alpha = 1f;
            _addedScoreRectTransform.anchoredPosition = _addedScoreInitialPosition;
            _addedScoreRectTransform.localScale = _addedScoreInitialScale;
            _newRecordLabelInitialScale = newRecordLabel.transform.localScale;
            HideNewRecordMessage();
            UpdateScoreText(currentScore);
            SetHiScoreText(lastHiScore);
            
            addedScoreLabel.SetActive(false);
        }
        
        public void UpdateScoreText(int currentScore, int earnedPoints)
        {
            _scoreTween?.Kill();
            _scoreTween = DOTween.To(() => _displayedScore, value =>
                {
                    _displayedScore = value;
                    scoreText.text = value.ToString();
                }, currentScore, 0.32f)
                .SetEase(Ease.OutCubic)
                .SetLink(gameObject);

            scoreText.transform.DOKill();
            scoreText.transform.localScale = Vector3.one;
            scoreText.transform.DOPunchScale(Vector3.one * 0.12f, 0.28f, 5, 0.5f)
                .SetLink(gameObject);
            ShowAddedScoreLabel(earnedPoints);
        }

        private void UpdateScoreText(int currentScore)
        {
            scoreText.text = currentScore.ToString();
        }
        
        private void ShowAddedScoreLabel(int earnedPoints)
        {
            addedScoreText.text = $"+{earnedPoints}";
            
            LayoutRebuilder.ForceRebuildLayoutImmediate(_addedScoreRectTransform);
            _addedScoreSequence?.Kill();
            _addedScoreRectTransform.DOKill();
            _addedScoreCanvasGroup.DOKill();

            addedScoreLabel.SetActive(true);
            _addedScoreRectTransform.anchoredPosition = _addedScoreInitialPosition;
            _addedScoreRectTransform.localScale = _addedScoreInitialScale * 0.72f;
            _addedScoreCanvasGroup.alpha = 1f;

            _addedScoreSequence = DOTween.Sequence()
                .SetLink(addedScoreLabel)
                .Append(_addedScoreRectTransform.DOScale(_addedScoreInitialScale, 0.2f).SetEase(Ease.OutBack))
                .Join(_addedScoreRectTransform.DOAnchorPosY(_addedScoreInitialPosition.y + 24f, 0.5f)
                    .SetEase(Ease.OutCubic))
                .AppendInterval(0.12f)
                .Append(_addedScoreCanvasGroup.DOFade(0f, 0.22f))
                .OnComplete(() =>
                {
                    addedScoreLabel.SetActive(false);
                    _addedScoreCanvasGroup.alpha = 1f;
                    _addedScoreRectTransform.anchoredPosition = _addedScoreInitialPosition;
                    _addedScoreRectTransform.localScale = _addedScoreInitialScale;
                });
        }
        
        public void SetHiScoreText(int hiScoreValue)
        {
            hiScoreText.text = hiScoreValue.ToString();
        }
        
        public void ShowNewRecordLabel()
        {
            if (newRecordLabel.activeSelf)
                return;

            newRecordLabel.SetActive(true);
            var labelTransform = newRecordLabel.transform;
            labelTransform.localScale = _newRecordLabelInitialScale * 0.75f;
            _recordScaleTween?.Kill();
            _recordScaleTween = labelTransform.DOScale(_newRecordLabelInitialScale, 0.24f)
                .SetEase(Ease.OutBack)
                .SetLink(newRecordLabel);
        }
        
        public void ShowNewRecordMessage()
        {
            AudioManager.Instance.PlaySound("NewRecord");
            newRecordScreenMessage.SetActive(true);
            
            ShowNewRecordLabel();
        }
        
        public void HideNewRecordMessage()
        {
            newRecordScreenMessage.SetActive(false);
            newRecordLabel.SetActive(false);
            _recordScaleTween?.Kill();
            if (newRecordLabel != null)
                newRecordLabel.transform.localScale = _newRecordLabelInitialScale;
        }

        private void OnDestroy()
        {
            KillAnimations();
        }

        private void KillAnimations()
        {
            _scoreTween?.Kill();
            _addedScoreSequence?.Kill();
            _recordScaleTween?.Kill();

            if (scoreText != null)
                scoreText.transform.DOKill();
            if (_addedScoreRectTransform != null)
                _addedScoreRectTransform.DOKill();
            if (_addedScoreCanvasGroup != null)
                _addedScoreCanvasGroup.DOKill();
        }
    }
}