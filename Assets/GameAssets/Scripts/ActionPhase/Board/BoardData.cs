using UnityEngine;

namespace GameAssets.Scripts.ActionPhase
{
    [CreateAssetMenu(fileName = "BoardData", menuName = "ScriptableObjects/BoardData", order = 0)]
    public class BoardData : ScriptableObject
    {
        public Vector2Int gridSize = Vector2Int.one;
        
        [Header("Use cell animation data")]
        public float useCellsAnimationStartDelay;
        public float useCellsAnimationInterDelay;
        [Tooltip("Extra wait between the last placed block and the first cleared one. The ScoreLine sound is synced with it")]
        public float clearCellsAnimationExtraDelay = 0.22f;
        public Block.BlockAnimationData blockAnimationData = new Block.BlockAnimationData();
        
        [Header("Game Over animation data")]
        public float gameOverAnimationStartDelay;
        public float maxColumnFillVelocity;
        public float minColumnFillVelocity;
    }
}