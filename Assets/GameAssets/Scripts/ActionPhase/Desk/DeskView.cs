using GameAssets.Scripts.Tools;
using UnityEngine;

namespace GameAssets.Scripts.ActionPhase
{
    public class DeskView : MonoBehaviour
    {
        [SerializeField] private Transform[] usablePolyominoesPositions;
        
        public int UsablePolyominoesPositions => usablePolyominoesPositions.Length;


        public Polyomino InstantiatePolyominoInUsablePosition(int[,] polyominoShape, int posIndex, DeskData deskData)
        {
            if (posIndex < 0 || posIndex >= usablePolyominoesPositions.Length)
            {
                Log.Warning("DeskView", $"Trying to instantiate polyomino in position {posIndex} but there " +
                                        $"are only {usablePolyominoesPositions.Length} usable positions.");
                return null;
            }
            
            return ActionPhaseManager.Instance.polyominoFactory.CreatePolyomino(polyominoShape, 
                usablePolyominoesPositions[posIndex], deskData);
        }


        public void DestroyGameObject(GameObject gObject)
        {
            Destroy(gObject);
        }
    }
}