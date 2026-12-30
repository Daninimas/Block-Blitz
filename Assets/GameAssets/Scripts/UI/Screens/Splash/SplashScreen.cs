using System;
using DG.Tweening;
using GameAssets.Scripts.Managers.ScreenManager;
using UnityEngine;

namespace GameAssets.Scripts.UI.Screens.Splash
{
    public class SplashScreen : ScreenBase
    {
        [SerializeField] private RectTransform logo;
        [SerializeField] private float logoStartScale = 0.7f;
        [SerializeField] private float logoShowDuration = 0.45f;

        private Tween _logoTween;

        public override void Show(Action Show)
        {
            base.Show(Show);

            DoLogoAnimation();
        }

        private void DoLogoAnimation()
        {
            _logoTween?.Kill();
            logo.localScale = Vector3.one * logoStartScale;
            _logoTween = logo.DOScale(Vector3.one, logoShowDuration)
                .SetEase(Ease.OutBack)
                .SetLink(gameObject);
        }
    }
}
