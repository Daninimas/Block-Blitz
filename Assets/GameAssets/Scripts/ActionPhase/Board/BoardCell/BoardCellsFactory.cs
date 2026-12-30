using UnityEngine;

namespace GameAssets.Scripts.ActionPhase
{
    public class BoardCellsFactory : MonoBehaviour
    {
        [SerializeField] private BoardCellView boardCellPrefab;

        public BoardCell[,] CreateBoardCells(Vector2Int gridSize, Transform cellsParent, 
            Block.BlockAnimationData blockAnimationData)
        {
            int maxRows = gridSize.y;
            int maxCols = gridSize.x;
            
            BoardCell[,] newGrid = new BoardCell[maxRows, maxCols];
            
            for (var c = 0; c < maxCols; c++)
            {
                for (var r = 0; r < maxRows; r++)
                {
                    BoardCellView newBoardCellView = Instantiate(boardCellPrefab, cellsParent);
                    
                    BoardCell newBoardCell = new BoardCell.Builder()
                        .Build(newBoardCellView, blockAnimationData);  
                    
                    newGrid[r, c] = newBoardCell;
                    
                    SetCellInPosition(newBoardCellView.transform, r, c, gridSize);
                }
            }
            
            return newGrid;
        }

        private void SetCellInPosition(Transform cellTransform, int r, int c, Vector2Int gridSize)
        {
            Vector2 cellSize = ActionPhaseManager.Instance.BlockSize;
            Vector2 cellCenter = new Vector2(cellSize.x / 2f, cellSize.y / 2f);
            
            Vector2 topLeftCorner = new Vector2(gridSize.x * cellSize.x / 2f, gridSize.y * cellSize.y / 2f);
            
            cellTransform.localPosition = new Vector3(c * cellSize.x - topLeftCorner.x + cellCenter.x, 
                -r * cellSize.y + topLeftCorner.y - cellCenter.y, 0f);
        }
    }
}