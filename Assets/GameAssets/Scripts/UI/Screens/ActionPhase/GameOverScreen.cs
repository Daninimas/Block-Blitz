using System;
using System.Collections;
using GameAssets.Scripts.Managers.Audio;
using GameAssets.Scripts.Managers.SceneController;
using GameAssets.Scripts.Managers.ScreenManager;
using GameAssets.Scripts.UI.Screens.Common;
using UnityEngine;

namespace GameAssets.Scripts.UI.Screens
{
    public class GameOverScreen : ScreenBase
    {
        public class GameOverScreenData
        {
            public int finalScore;
            public int lastHiScore;
            public bool isNewRecord;
            public bool isSurrender;
        }
        
        [SerializeField] private TMPro.TextMeshProUGUI scoreValueText;
        [SerializeField] private TMPro.TextMeshProUGUI hiScoreValueText;
        [SerializeField] private TMPro.TextMeshProUGUI gameOverReasonText;
        [SerializeField] private GameObject[] newRecordElements;
        [SerializeField] private Color scoreColor = Color.white;
        [SerializeField] private Color newRecordScoreColor = Color.white;
        [SerializeField] private float playMusicDelay;

        private const string NoSpaceReason = "THERE IS NO SPACE!";
        private const string SurrenderReason = "YOU GAVE UP!";

        public override void Setup(object data)
        {
            base.Setup(data);

            if (data is GameOverScreenData screenData)
            {
                SetScreenData(screenData);
            }
        }

        private void SetScreenData(GameOverScreenData screenData)
        {
            scoreValueText.text = screenData.finalScore.ToString();
            hiScoreValueText.text = screenData.lastHiScore.ToString();
            gameOverReasonText.text = screenData.isSurrender ? SurrenderReason : NoSpaceReason;
            
            ActivateNewRecordElements(screenData.isNewRecord);
        }

        private void ActivateNewRecordElements(bool isNewRecord)
        {
            scoreValueText.color = isNewRecord ? newRecordScoreColor : scoreColor;
            
            foreach (GameObject newRecordElement in newRecordElements)
            {
                newRecordElement.SetActive(isNewRecord);
            }
        }

        public override void Show(Action Show)
        {
            base.Show(Show);

            StartCoroutine(PlayGameOverSoundWithDelay());
        }


        #region Buttons behaviour

        public void ReloadGamePressed()
        {
            ScreenManager.Instance.Show<LoadScreen>();
            
            SceneController.Instance.ReloadScene();
        }
        
        public void MainMenuButtonPressed()
        {
            ScreenManager.Instance.Show<LoadScreen>();
            
            SceneController.Instance.LoadScene(SceneController.SceneName.MainMenu);
        }

        #endregion

        public IEnumerator PlayGameOverSoundWithDelay()
        {
            yield return new WaitForSeconds(playMusicDelay);
            
            AudioManager.Instance.PlayMusic("GameOverMusic");
            AudioManager.Instance.PlaySound("GameOver");
            
        }
    }
}