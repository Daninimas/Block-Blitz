using GameAssets.Scripts.Tools.Interfaces;
using UnityEngine;

namespace GameAssets.Scripts.ActionPhase
{
    public class ParticleEffects : IController
    {
        private readonly ParticleEffectsView _view;
        private readonly ParticleEffectsModel _model;


        #region Event subscription

        private void SubscribeEvents()
        {
            UnsubscribeEvents();
            
            var apManager = ActionPhaseManager.Instance;
            apManager.board.OnBlockPlaced += PlayBlockPlacedEffect;
            apManager.board.OnBlockCleared += PlayBlockClearedEffect;
            apManager.board.OnLinesCleared += PlayComboEffect;
            apManager.desk.OnDragStarted += StartDragTrail;
            apManager.desk.OnDragEnded += StopDragTrail;
            apManager.scoreController.OnNewRecordReached += PlayNewRecordEffect;
        }

        private void UnsubscribeEvents()
        {
            var apManager = ActionPhaseManager.Instance;
            apManager.board.OnBlockPlaced -= PlayBlockPlacedEffect;
            apManager.board.OnBlockCleared -= PlayBlockClearedEffect;
            apManager.board.OnLinesCleared -= PlayComboEffect;
            apManager.desk.OnDragStarted -= StartDragTrail;
            apManager.desk.OnDragEnded -= StopDragTrail;
            apManager.scoreController.OnNewRecordReached -= PlayNewRecordEffect;
        }

        #endregion

        #region Construction

        ParticleEffects(ParticleEffectsView view, ParticleEffectsModel model)
        {
            _view = view;
            _model = model;
            
            SubscribeEvents();
        }

        public class Builder
        {
            public ParticleEffects Build(ParticleEffectsView view, ParticleEffectsData data)
            {
                return new ParticleEffects(view, new ParticleEffectsModel(data));
            }
        }

        #endregion

        #region Destruction

        public void Destroy()
        {
            UnsubscribeEvents();
        }

        #endregion

        #region Drag trail

        private void StartDragTrail(Polyomino polyomino)
        {
            _view.StartDragTrail(polyomino.BlockContainerTransform, GetPolyominoSize(polyomino), polyomino.blocksColorData, 
                _model.data.dragTrailDistancePerParticle, _model.data.dragTrailMaxParticlesPerFrame);
        }

        private void StopDragTrail(Polyomino polyomino)
        {
            _view.StopDragTrail();
        }

        private static Vector2 GetPolyominoSize(Polyomino polyomino)
        {
            var blockSize = ActionPhaseManager.Instance.BlockSize;
            
            return new Vector2(polyomino.blocksShape.GetLength(1) * blockSize.x, 
                polyomino.blocksShape.GetLength(0) * blockSize.y);
        }

        #endregion

        #region Board

        private void PlayBlockPlacedEffect(Vector3 position, Block.BlockColorData blockColorData, float delay)
        {
            _view.PlayBlockPlaced(position, blockColorData, _model.data.placeChipsPerBlock, delay);
        }

        private void PlayBlockClearedEffect(Vector3 position, Block.BlockColorData blockColorData, int clearedLines, 
            float delay)
        {
            var data = _model.data;
            int chips = Mathf.Min(data.clearChipsPerBlock + data.clearChipsPerExtraLine * (clearedLines - 1), 
                data.clearMaxChipsPerBlock);
            
            _view.PlayBlockCleared(position, blockColorData, chips, data.clearSparksPerBlock, delay);
        }

        private void PlayComboEffect(int clearedLines, float delay)
        {
            var data = _model.data;
            
            if (clearedLines < data.comboMinLines)
                return;
            
            int particles = Mathf.Min(data.comboParticles + data.comboParticlesPerExtraLine * (clearedLines - data.comboMinLines), 
                data.comboMaxParticles);
            
            _view.PlayCombo(ActionPhaseManager.Instance.board.CenterPosition, particles, delay);
        }

        #endregion

        private void PlayNewRecordEffect(int newRecord)
        {
            _view.PlayConfetti(ActionPhaseManager.Instance.blockColorsDirectory, _model.data.confettiParticles);
        }
    }
}
