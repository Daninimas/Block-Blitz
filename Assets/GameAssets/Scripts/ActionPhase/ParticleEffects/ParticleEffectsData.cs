using UnityEngine;

namespace GameAssets.Scripts.ActionPhase
{
    /// <summary>
    /// How many particles are emitted. The look (speed, size, lifetime, gravity) is in the ParticleEffects prefab
    /// </summary>
    [CreateAssetMenu(fileName = "ParticleEffectsData", menuName = "ScriptableObjects/ParticleEffectsData", order = 0)]
    public class ParticleEffectsData : ScriptableObject
    {
        [Header("Drag trail")]
        [Tooltip("World units that the polyomino has to move to leave a particle")]
        public float dragTrailDistancePerParticle = 0.15f;
        public int dragTrailMaxParticlesPerFrame = 4;
        
        [Header("Polyomino placed")]
        public int placeChipsPerBlock = 5;
        
        [Header("Block cleared")]
        public int clearChipsPerBlock = 7;
        [Tooltip("Chips added to each block for each cleared line after the first one")]
        public int clearChipsPerExtraLine = 2;
        public int clearMaxChipsPerBlock = 13;
        public int clearSparksPerBlock = 3;
        
        [Header("Combo (several lines at the same time)")]
        public int comboMinLines = 2;
        public int comboParticles = 30;
        [Tooltip("Particles added for each cleared line after the minimum")]
        public int comboParticlesPerExtraLine = 15;
        public int comboMaxParticles = 90;
        
        [Header("New record")]
        public int confettiParticles = 90;
    }
}
