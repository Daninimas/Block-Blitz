using System.Collections;
using GameAssets.Scripts.Managers.SceneController;
using GameAssets.Scripts.UI.Screens.Common;
using GameAssets.Scripts.UI.Screens.Splash;
using UnityEngine;

namespace GameAssets.Scripts.Managers.SceneInitializer
{
    /// <summary>
    /// First scene of the game. It is the only one that contains the persistent managers, so it must be loaded only once
    /// </summary>
    public class SplashSceneInitializer : SceneInitializerBase
    {
        [SerializeField] private float minSplashDuration = 1.5f;

        protected override void OnEnable()
        {
            OnManagersLoaded += ShowSplashScreen;
            base.OnEnable();
        }
        
        protected override void OnDisable()
        {
            OnManagersLoaded -= ShowSplashScreen;
            base.OnDisable();
        }

        private void ShowSplashScreen()
        {
            ScreenManager.ScreenManager.Instance.Show<SplashScreen>();
            StartCoroutine(LoadMainMenuWithDelay());
        }

        private IEnumerator LoadMainMenuWithDelay()
        {
            yield return new WaitForSeconds(minSplashDuration);
            
            ScreenManager.ScreenManager.Instance.Show<LoadScreen>();
            SceneController.SceneController.Instance.LoadScene(SceneController.SceneController.SceneName.MainMenu);
        }
    }
}
