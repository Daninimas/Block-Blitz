using UnityEngine;

namespace GameAssets.Scripts.ActionPhase
{
    [CreateAssetMenu(fileName = "CameraEffectsData", menuName = "ScriptableObjects/CameraEffectsData", order = 0)]
    public class CameraEffectsData : ScriptableObject
    {
        [Header("Shake when lines are cleared")]
        public float shakeDuration = 0.3f;
        public float shakeStrength = 0.05f;
        [Tooltip("Strength added for each cleared line after the first one")]
        public float shakeStrengthPerExtraLine = 0.03f;
        public float shakeMaxStrength = 0.15f;
        public int shakeVibrato = 20;
        
        [Header("Bloom pulse when lines are cleared")]
        [Tooltip("Intensity added to the one in the volume profile")]
        public float bloomPulseIntensity = 0.8f;
        public float bloomPulseIntensityPerExtraLine = 0.4f;
        public float bloomPulseMaxIntensity = 2f;
        public float bloomPulseInDuration = 0.08f;
        public float bloomPulseOutDuration = 0.45f;
    }
}