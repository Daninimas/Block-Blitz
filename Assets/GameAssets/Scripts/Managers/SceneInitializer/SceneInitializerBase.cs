using System;
using GameAssets.Scripts.Managers.SceneInitializer;
using GameAssets.Scripts.Tools;
using UnityEngine;


/// <summary>
/// Implement this interface to initialize the scene
/// </summary>

namespace GameAssets.Scripts.Managers.SceneController
{
    public abstract class SceneInitializerBase : Singleton<SceneInitializerBase>
    {
        [SerializeField] public SceneManagers managerData = new SceneManagers();
        public event Action OnManagersLoaded;

        private bool _managersAttached;


        protected virtual void OnEnable()
        {
            SceneController.Instance.OnSceneLoaded += OnSceneLoaded;
        }

        protected virtual void OnDisable()
        {
            // The persistent managers can be already destroyed when the game is closing
            if (SceneController.Instance != null)
                SceneController.Instance.OnSceneLoaded -= OnSceneLoaded;

            DetachManagers();
        }

        // Without this, every load of the scene would leave its managers registered in the ManagersLoader
        private void DetachManagers()
        {
            if (!_managersAttached)
                return;

            _managersAttached = false;

            if (ManagersLoader.Instance != null)
                ManagersLoader.Instance.DetachSceneManagers(managerData);
        }

        /// <summary>
        /// For correct use, use first base.NameMethod when you override method
        /// </summary>
        protected virtual void OnSceneLoaded(SceneController.SceneName scene)
        {
            SceneController.Instance.OnSceneLoaded -= OnSceneLoaded;
            ManagersLoader.Instance.AttachSceneManagers(managerData);
            _managersAttached = true;
            ManagersLoader.Instance.InitializeSceneManagers(managerData.managersSceneId, OnManagersLoaded);
        }
    }
}