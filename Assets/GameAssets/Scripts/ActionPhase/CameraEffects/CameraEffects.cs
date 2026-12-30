using GameAssets.Scripts.Tools.Interfaces;
using UnityEngine;

namespace GameAssets.Scripts.ActionPhase
{
    public class CameraEffects : IController
    {
        private readonly CameraEffectsView _view;
        private readonly CameraEffectsModel _model;


        #region Event subscription

        private void SubscribeEvents()
        {
            UnsubscribeEvents();
            
            ActionPhaseManager.Instance.board.OnLinesCleared += PlayLinesClearedEffects;
        }

        private void UnsubscribeEvents()
        {
            ActionPhaseManager.Instance.board.OnLinesCleared -= PlayLinesClearedEffects;
        }

        #endregion

        #region Construction

        CameraEffects(CameraEffectsView view, CameraEffectsModel model)
        {
            _view = view;
            _model = model;
            
            _view.SetUp();
            
            SubscribeEvents();
        }

        public class Builder
        {
            public CameraEffects Build(CameraEffectsView view, CameraEffectsData data)
            {
                return new CameraEffects(view, new CameraEffectsModel(data));
            }
        }

        #endregion

        #region Destruction

        public void Destroy()
        {
            UnsubscribeEvents();
        }

        #endregion

        private void PlayLinesClearedEffects(int clearedLines, float delay)
        {
            var data = _model.data;
            int extraLines = clearedLines - 1;
            
            float shakeStrength = Mathf.Min(data.shakeStrength + data.shakeStrengthPerExtraLine * extraLines, 
                data.shakeMaxStrength);
            float bloomIntensity = Mathf.Min(data.bloomPulseIntensity + data.bloomPulseIntensityPerExtraLine * extraLines, 
                data.bloomPulseMaxIntensity);
            
            _view.DoShakeAnimation(shakeStrength, data.shakeDuration, data.shakeVibrato, delay);
            _view.DoBloomPulseAnimation(bloomIntensity, data.bloomPulseInDuration, data.bloomPulseOutDuration, delay);
        }
    }
}