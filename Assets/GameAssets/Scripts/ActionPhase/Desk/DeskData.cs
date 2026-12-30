using UnityEngine;

namespace GameAssets.Scripts.ActionPhase
{
    [CreateAssetMenu(fileName = "DeskData", menuName = "ScriptableObjects/DeskData", order = 0)]
    public class DeskData : ScriptableObject
    {
        public Vector2 polyominoHoverExtraDistance = Vector2.zero;
        public int maxRetriesToFindUsablePolyominoesShapes = 0;
        
        [Header("Polyomino scale and return animation data")]
        public float scaleDuration = 0.16f;
        public float returnDuration = 0.2f;
        [Tooltip("Degrees of the shake when the polyomino can't be placed")]
        public float returnShakeAngle = 10f;
        public float returnShakeDuration = 0.3f;
        
        [Header("Polyomino drag tilt animation data")]
        [Tooltip("Degrees for each world unit per second of horizontal speed")]
        public float dragTiltFactor = 0.8f;
        public float dragTiltMaxAngle = 8f;
        public float dragTiltDuration = 0.1f;
        public float dragTiltRecoverDuration = 0.25f;
    }
}