using System;
using System.Collections;
using GameAssets.Scripts.ActionPhase.Score;
using GameAssets.Scripts.Managers.Audio;
using GameAssets.Scripts.Managers.ScreenManager;
using GameAssets.Scripts.Tools;
using GameAssets.Scripts.Tools.Interfaces;
using GameAssets.Scripts.UI.Screens;
using GameAssets.Scripts.UI.Screens.Common;
using UnityEngine;
using UnityEngine.Serialization;

namespace GameAssets.Scripts.ActionPhase
{
    public class ActionPhaseManager : Singleton<ActionPhaseManager>, IManageable
    {
        [Header("Factories")]
        public BoardCellsFactory boardCellsFactory;
        [FormerlySerializedAs("cellFactory")] public BlockFactory blockFactory;
        public PolyominoFactory polyominoFactory;
        
        [Header("Data directories")]
        public BlockColorsDirectory blockColorsDirectory;
        public PolyominoDirectory polyominoDirectory;
        
        [Space(10)]
        [Header("Board configuration")]
        [SerializeField] BoardView boardView;
        [SerializeField] BoardData boardData;
        public Board board;
        
        [Space(10)]
        [Header("Desk configuration")]
        [SerializeField] DeskView deskView;
        [SerializeField] DeskData deskData;
        public Desk desk;
        
        [Space(10)]
        [Header("Score controller configuration")]
        [SerializeField] ScoreData scoreData;
        public ScoreController scoreController;
        
        [Space(10)]
        [Header("Camera effects configuration")]
        [SerializeField] CameraEffectsView cameraEffectsView;
        [SerializeField] CameraEffectsData cameraEffectsData;
        public CameraEffects cameraEffects;
        
        [Space(10)]
        [Header("Particle effects configuration")]
        [SerializeField] ParticleEffectsView particleEffectsView;
        [SerializeField] ParticleEffectsData particleEffectsData;
        public ParticleEffects particleEffects;
        
        private HUDScreen _hudScreen;
        
        [FormerlySerializedAs("cellSize")]
        [Space(10)]
        [Header("Common game configuration")]
        public Vector2 blockSize = Vector2.one;
        public Vector2 BlockSize => blockSize;
        
        public bool initialized { get; set; }

        private bool _isGameOver;

        public event Action OnGameOver;
        
        
        #region Event subscription

        private void SubscribeEvents()
        {
            UnsubscribeEvents();

            desk.OnUnableToPlaceMorePolyominoes += ManageNoSpaceGameOver;
        }

        private void UnsubscribeEvents()
        {
            desk.OnUnableToPlaceMorePolyominoes -= ManageNoSpaceGameOver;
        }

        #endregion

        private void OnDestroy()
        {
            UnloadData();
        }

        public IEnumerator LoadAssets()
        {
            // ------- WORLD ELEMENTS -------
            board = new Board.Builder()
                .Build(boardView, boardData);
            
            desk = new Desk.Builder()
                .Build(deskView, deskData);
            
            cameraEffects = new CameraEffects.Builder()
                .Build(cameraEffectsView, cameraEffectsData);
            
            
            // ------- UI Elements -------
            
            _hudScreen = ScreenManager.Instance.Show<HUDScreen>();
            
            scoreController = new ScoreController.Builder()
                .Build(_hudScreen.scoreView, scoreData);
            
            // ------- Effects that depend on the previous systems -------
            particleEffects = new ParticleEffects.Builder()
                .Build(particleEffectsView, particleEffectsData);
            
            // ------- Finish initialization -------
            SubscribeEvents();
            AudioManager.Instance.PlayMusic("ActionPhaseMusic");
            
            ScreenManager.Instance.Hide<LoadScreen>();
            initialized = true;
            yield break;
        }

        public void UnloadData()
        {
            UnsubscribeEvents();
            
            particleEffects.Destroy();
            board.Destroy();
            desk.Destroy();
            scoreController.Destroy();
            cameraEffects.Destroy();
        }


        #region Game over

        private void ManageNoSpaceGameOver()
        {
            ManageGameOver(false);
        }

        private void ManageGameOver(bool isSurrender)
        {
            if (_isGameOver)
                return;

            _isGameOver = true;
            
            var screenData = new GameOverScreen.GameOverScreenData
            {
                finalScore = scoreController.GetCurrentScore(),
                lastHiScore = scoreController.GetLastHiScore(),
                isNewRecord = scoreController.IsNewRecord(),
                isSurrender = isSurrender
            };
            
            ScreenManager.Instance.Show<GameOverScreen>(screenData);
            
            OnGameOver?.Invoke();
        }

        #endregion


        #region Surrender

        /// <summary>
        /// Asks the player for confirmation. The desk is blocked meanwhile, so another finger can't place a polyomino
        /// </summary>
        public void RequestSurrender()
        {
            if (!initialized || _isGameOver || desk.IsDragging)
                return;

            desk.SetInteractable(false);
            ScreenManager.Instance.Show<SurrenderScreen>();
        }

        public void CancelSurrender()
        {
            ScreenManager.Instance.Destroy<SurrenderScreen>();
            desk.SetInteractable(true);
        }

        public void ConfirmSurrender()
        {
            ScreenManager.Instance.Destroy<SurrenderScreen>();
            ManageGameOver(true);
        }

        #endregion
    }
}