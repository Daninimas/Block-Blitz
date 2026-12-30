using GameAssets.Scripts.ActionPhase;
using GameAssets.Scripts.Managers.ScreenManager;

namespace GameAssets.Scripts.UI.Screens
{
    public class SurrenderScreen : ScreenBase
    {
        #region Buttons behaviour

        public void ConfirmButtonPressed()
        {
            ActionPhaseManager.Instance.ConfirmSurrender();
        }

        public void CancelButtonPressed()
        {
            ActionPhaseManager.Instance.CancelSurrender();
        }

        #endregion
    }
}
