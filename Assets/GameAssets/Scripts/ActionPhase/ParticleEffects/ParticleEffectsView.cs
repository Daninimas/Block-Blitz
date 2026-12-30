using DG.Tweening;
using UnityEngine;

namespace GameAssets.Scripts.ActionPhase
{
    /// <summary>
    /// There is only one particle system for each effect. They don't emit by themselves, this class emits the particles 
    /// in the needed position, so nothing is instantiated during the game
    /// </summary>
    public class ParticleEffectsView : MonoBehaviour
    {
        [SerializeField] private ParticleSystem dragTrailParticles;
        [SerializeField] private ParticleSystem placeChipsParticles;
        [SerializeField] private ParticleSystem clearChipsParticles;
        [SerializeField] private ParticleSystem clearSparksParticles;
        [SerializeField] private ParticleSystem comboParticles;
        [SerializeField] private ParticleSystem confettiParticles;
        
        private Transform _dragTrailTarget;
        private Block.BlockColorData _dragTrailColorData;
        private Vector3 _dragTrailLastPosition;
        private float _dragTrailPendingDistance;
        private float _dragTrailDistancePerParticle;
        private int _dragTrailMaxParticlesPerFrame;


        private void LateUpdate()
        {
            UpdateDragTrail();
        }

        #region Drag trail

        public void StartDragTrail(Transform target, Vector2 targetSize, Block.BlockColorData blockColorData, 
            float distancePerParticle, int maxParticlesPerFrame)
        {
            _dragTrailTarget = target;
            _dragTrailColorData = blockColorData;
            _dragTrailLastPosition = target.position;
            _dragTrailPendingDistance = 0f;
            _dragTrailDistancePerParticle = Mathf.Max(0.01f, distancePerParticle);
            _dragTrailMaxParticlesPerFrame = maxParticlesPerFrame;
            
            var shape = dragTrailParticles.shape;
            shape.scale = new Vector3(targetSize.x, targetSize.y, 0f);
        }

        public void StopDragTrail()
        {
            _dragTrailTarget = null;
        }

        private void UpdateDragTrail()
        {
            if (_dragTrailTarget == null)
                return;
            
            Vector3 position = _dragTrailTarget.position;
            _dragTrailPendingDistance += Vector3.Distance(position, _dragTrailLastPosition);
            _dragTrailLastPosition = position;
            
            int particles = Mathf.FloorToInt(_dragTrailPendingDistance / _dragTrailDistancePerParticle);
            _dragTrailPendingDistance -= particles * _dragTrailDistancePerParticle;
            
            EmitBlockChips(dragTrailParticles, position, _dragTrailColorData, 
                Mathf.Min(particles, _dragTrailMaxParticlesPerFrame));
        }

        #endregion

        #region Board

        public void PlayBlockPlaced(Vector3 position, Block.BlockColorData blockColorData, int chips, float delay)
        {
            PlayWithDelay(delay, () => EmitBlockChips(placeChipsParticles, position, blockColorData, chips));
        }

        public void PlayBlockCleared(Vector3 position, Block.BlockColorData blockColorData, int chips, int sparks, float delay)
        {
            PlayWithDelay(delay, () =>
            {
                EmitBlockChips(clearChipsParticles, position, blockColorData, chips);
                Emit(clearSparksParticles, position, sparks);
            });
        }

        public void PlayCombo(Vector3 position, int particles, float delay)
        {
            PlayWithDelay(delay, () => Emit(comboParticles, position, particles));
        }

        #endregion

        public void PlayConfetti(BlockColorsDirectory blockColorsDirectory, int particles)
        {
            Vector3 position = GetScreenTopPosition() + confettiParticles.transform.localPosition;
            
            for (int i = 0; i < particles; i++)
                Emit(confettiParticles, position, 1, blockColorsDirectory.GetRandomBlockColor().mainColor);
        }

        // The visible height depends on the aspect ratio of the screen
        private static Vector3 GetScreenTopPosition()
        {
            Vector3 position = Camera.main.ViewportToWorldPoint(new Vector3(0.5f, 1f, 0f));
            position.z = 0f;
            return position;
        }

        #region Emission

        private void PlayWithDelay(float delay, TweenCallback emit)
        {
            if (delay <= 0f)
            {
                emit();
                return;
            }
            
            // Same clock as the delay of Block.DoHideAnimation, so they are always synced
            DOVirtual.DelayedCall(delay, emit)
                .SetLink(gameObject);
        }

        // Each chip has one of the colors of the block, so they look like pieces of it
        private static void EmitBlockChips(ParticleSystem particles, Vector3 position, Block.BlockColorData blockColorData, 
            int count)
        {
            for (int i = 0; i < count; i++)
            {
                Color color = Random.Range(0, 3) switch
                {
                    0 => blockColorData.topColor,
                    1 => blockColorData.semiGlowColor,
                    _ => blockColorData.mainColor
                };
                
                Emit(particles, position, 1, color);
            }
        }

        private static void Emit(ParticleSystem particles, Vector3 position, int count, Color? color = null)
        {
            if (count <= 0)
                return;
            
            var emitParams = new ParticleSystem.EmitParams
            {
                position = position,
                applyShapeToPosition = true
            };
            
            // Without a color, the particles use the one in the prefab
            if (color.HasValue)
                emitParams.startColor = color.Value;
            
            particles.Emit(emitParams, count);
        }

        #endregion
    }
}
