using DG.Tweening;
using GameAssets.Scripts.Tools;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace GameAssets.Scripts.ActionPhase
{
    public class CameraEffectsView : MonoBehaviour
    {
        [SerializeField] private Transform cameraTransform;
        [SerializeField] private Volume volume;

        private Vector3 _cameraInitialPosition;
        private Bloom _bloom;
        private float _bloomInitialIntensity;
        private Sequence _shakeSequence;
        private Sequence _bloomSequence;


        public void SetUp()
        {
            _cameraInitialPosition = cameraTransform.localPosition;

            // volume.profile is a copy, so the asset is not modified
            if (volume.profile.TryGet(out _bloom))
                _bloomInitialIntensity = _bloom.intensity.value;
            else
                Log.Warning("CameraEffectsView", "The volume profile doesn't have a Bloom override");
        }

        private void OnDestroy()
        {
            _shakeSequence?.Kill();
            _bloomSequence?.Kill();
        }

        public void DoShakeAnimation(float strength, float duration, int vibrato, float delay)
        {
            _shakeSequence?.Kill();
            cameraTransform.localPosition = _cameraInitialPosition;

            _shakeSequence = DOTween.Sequence()
                .SetLink(gameObject)
                .AppendInterval(delay)
                .Append(cameraTransform.DOShakePosition(duration, new Vector3(strength, strength, 0f), vibrato))
                .OnComplete(() => cameraTransform.localPosition = _cameraInitialPosition);
        }

        public void DoBloomPulseAnimation(float extraIntensity, float inDuration, float outDuration, float delay)
        {
            if (_bloom == null)
                return;

            _bloomSequence?.Kill();

            _bloomSequence = DOTween.Sequence()
                .SetLink(gameObject)
                .AppendInterval(delay)
                .Append(CreateBloomTween(_bloomInitialIntensity + extraIntensity, inDuration).SetEase(Ease.OutQuad))
                .Append(CreateBloomTween(_bloomInitialIntensity, outDuration).SetEase(Ease.InOutQuad));
        }

        private Tween CreateBloomTween(float targetIntensity, float duration)
        {
            return DOTween.To(() => _bloom.intensity.value, value => _bloom.intensity.value = value, 
                targetIntensity, duration);
        }
    }
}