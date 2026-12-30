using System;
using System.Collections.Generic;
using System.Linq;
using GameAssets.Scripts.Managers.Audio;
using GameAssets.Scripts.Tools;
using GameAssets.Scripts.Tools.Interfaces;
using UnityEngine;
using Random = UnityEngine.Random;

namespace GameAssets.Scripts.ActionPhase
{
    public class Board : IController
    {
        private readonly BoardView _boardView;
        private readonly BoardModel _boardModel;
        
        private readonly BoardCell[,] _grid;
        
        private readonly List<BoardCell> _hoveredCells = new ();
        
        private Vector2Int _lastHoveredGridPos; // Cell of the top left corner of the hovered polyomino
        
        private readonly List<int> _highlightedFullRows = new ();
        private readonly List<int> _highlightedFullColumns = new ();
        
        private bool _interactable;
        
        public Vector2Int GridSize => new Vector2Int(_grid.GetLength(1), _grid.GetLength(0));
        public Vector3 CenterPosition => _boardView.GetCellsParent().position;
        
        /// <summary>
        /// Polyomino -> the placed polyomino
        /// List<int> -> list of scored rows
        /// List<int> -> list of scored columns
        /// </summary>
        public event Action<Polyomino, List<int>, List<int>> OnPolyominoPlacedAndScored;
        
        /// <summary>
        /// int -> number of cleared lines (rows + columns)
        /// float -> delay until the first block starts to disappear
        /// </summary>
        public event Action<int, float> OnLinesCleared;
        
        /// <summary>
        /// Vector3 -> world position of the cell
        /// BlockColorData -> colors of the block
        /// float -> delay until the block reaches its cell
        /// </summary>
        public event Action<Vector3, Block.BlockColorData, float> OnBlockPlaced;
        
        /// <summary>
        /// Vector3 -> world position of the cell
        /// BlockColorData -> original colors of the block, not the highlighted ones
        /// int -> number of cleared lines (rows + columns)
        /// float -> delay until the block starts to shrink
        /// </summary>
        public event Action<Vector3, Block.BlockColorData, int, float> OnBlockCleared;
        
        
        #region Event subscription

        private void SubscribeEvents()
        {
            UnsubscribeEvents();
            
            ActionPhaseManager.Instance.OnGameOver += PlayGameOverAnimation;
        }

        private void UnsubscribeEvents()
        {
            ActionPhaseManager.Instance.OnGameOver -= PlayGameOverAnimation;
        }

        #endregion

        #region Construction
        
        Board(BoardView view, BoardModel boardModel)
        {
            _boardView = view;
            _boardModel = boardModel;
            
            _grid = ActionPhaseManager.Instance.boardCellsFactory.CreateBoardCells(_boardModel.boardData.gridSize, 
                _boardView.GetCellsParent(), _boardModel.boardData.blockAnimationData);
            
            _boardView.InitializeData(_boardModel.boardData.gridSize);

            SubscribeEvents();
            
            _interactable = true;
        }

        public class Builder
        {
            public Board Build(BoardView view, BoardData boardData)
            {
                return new Board(view, new BoardModel(boardData));
            }
        }
        
        #endregion
        
        #region Destruction

        public void Destroy()
        {
            UnsubscribeEvents();
        }
        
        #endregion
        
        // Returns if the polyomino can be placed
        public bool HoverByPolyomino(Polyomino polyomino)
        {
            if (!_interactable)
            {
                ClearHighlightedRowsAndColumns();
                return false;
            }
                
            polyomino.UnhighlightAllBlocks();
            ClearHoveredCells();
            //ClearHighlightedRowsAndColumns();

            if (!_boardView.IsPositionInsideRect(polyomino.BlockContainerTransform.position))
            {
                ClearHighlightedRowsAndColumns();
                return false;
            }
                
            
            Vector3 polyominoTopLeftCorner = polyomino.GetTopLeftBlockPosition();
            
            var localRelativePos = _boardView.GetRelativePosToTopLeftCorner(polyominoTopLeftCorner);
            Vector2Int gridPos = new ()
            {
                x = Mathf.FloorToInt(Tools.Tools.NormalizeValues(0f, _grid.GetLength(1), 0f, 1f, localRelativePos.x)),
                y = Mathf.FloorToInt(Tools.Tools.NormalizeValues(0f, _grid.GetLength(0), 0f, 1f, localRelativePos.y))
            };

            (bool, List<Vector2Int>) canPlacePolyominoInPos = CanPlacePolyominoInPos(polyomino.blocksShape, gridPos);

            if (!canPlacePolyominoInPos.Item1)
            {
                ClearHighlightedRowsAndColumns();
                return false;
            }
            
            _lastHoveredGridPos = gridPos;
            SetHoveredCells(canPlacePolyominoInPos.Item2);
                
            HighlightFullRows();
            HighlightFullColumns();
            HighlightPolyominoBlocks(polyomino, gridPos);

            return true;
        }

        /// <summary>
        /// Check if the polyomino can be placed in the selected position
        /// </summary>
        /// <returns>
        /// bool -> return if the polyomino can be placed
        /// List<Vector2Int> -> list of checked and valid cells, ONLY used for the hover cells
        /// </returns>
        private (bool, List<Vector2Int>) CanPlacePolyominoInPos(int[,] polyominoShape, Vector2Int polyominoGridPos)
        {
            List<Vector2Int> validCells = new List<Vector2Int>();
            bool allCellsAreValid = true;
            
            for (int r = 0; r < polyominoShape.GetLength(0); r++)
            {
                if (!allCellsAreValid)
                    break;
                
                for (int c = 0; c < polyominoShape.GetLength(1); c++)
                {
                    if(polyominoShape[r, c] == 0)
                        continue;
                    
                    Vector2Int cellPosToCheck = polyominoGridPos + new Vector2Int(c, r);

                    if (!IsValidCell(cellPosToCheck))
                    {
                        allCellsAreValid = false;
                        break;
                    }
                    
                    validCells.Add(cellPosToCheck);
                }
            }

            return (allCellsAreValid, validCells);
        }

        private bool IsValidCell(Vector2Int gridPos)
        {
            int gridPosCol = gridPos.x;
            int gridPosRow = gridPos.y;
            
            if(gridPosCol < 0 || gridPosCol >= _grid.GetLength(1) 
                             || gridPosRow < 0 || gridPosRow >= _grid.GetLength(0)
                             || _grid[gridPosRow, gridPosCol].currentState == CellState.Used)
                return false;
            
            return true;
        }

        public void ClearHoveredCells()
        {
            foreach (var hoveredCell in _hoveredCells)
            {
                if(hoveredCell.currentState == CellState.Hovered)
                    hoveredCell.SetFree();
            }
            _hoveredCells.Clear();
        }

        private void SetHoveredCells(List<Vector2Int> hoveredCellsIndex)
        {
            foreach (var hoveredCellIndex in hoveredCellsIndex)
            {
                BoardCell hoveredCell = _grid[hoveredCellIndex.y, hoveredCellIndex.x];
                hoveredCell.SetHovered();
                _hoveredCells.Add(hoveredCell);
            }
        }

        #region Confirm polyomino placement

        public void PlacePolyominoInLastHoveredPos(Polyomino polyomino)
        {
            ConfirmHoveredCellsAsPlacedPolyomino(polyomino);
        }

        private void ConfirmHoveredCellsAsPlacedPolyomino(Polyomino polyomino)
        {
            float placementAnimationDuration = SetHoveredCellsAsUsedWithAnimation(polyomino);
            _hoveredCells.Clear();
            
            ScoreFullRowsAndColumns(placementAnimationDuration);
            
            OnPolyominoPlacedAndScored?.Invoke(polyomino, _highlightedFullRows, _highlightedFullColumns);
            
            _highlightedFullRows.Clear();
            _highlightedFullColumns.Clear();
        }

        private float SetHoveredCellsAsUsedWithAnimation(Polyomino polyomino)
        {
            Vector3 droppedOffset = polyomino.GetTopLeftBlockPosition() - _boardView.GetCellWorldPosition(_lastHoveredGridPos);
            droppedOffset.z = 0f;
            float currentDelay = _boardModel.boardData.useCellsAnimationStartDelay;
            
            foreach (var hoveredCell in _hoveredCells)
            {
                hoveredCell.SetUsedByPlacedBlock(polyomino.blocksColorData, droppedOffset, currentDelay);
                OnBlockPlaced?.Invoke(hoveredCell.WorldPosition, hoveredCell.blocksColorData, 
                    _boardModel.boardData.blockAnimationData.placeSnapDuration);
                
                currentDelay += _boardModel.boardData.useCellsAnimationInterDelay;
            }

            return Mathf.Max(0f, currentDelay - _boardModel.boardData.useCellsAnimationInterDelay) 
                   + _boardModel.boardData.clearCellsAnimationExtraDelay;
        }

        private void ScoreFullRowsAndColumns(float placementAnimationDuration)
        {
            var cellsToClear = new List<BoardCell>();
            var uniqueCells = new HashSet<BoardCell>();

            // Rows
            foreach (var highlightedFullRow in _highlightedFullRows)
            {
                for (int c = 0; c < _grid.GetLength(1); c++)
                {
                    var cell = _grid[highlightedFullRow, c];
                    if (uniqueCells.Add(cell))
                        cellsToClear.Add(cell);
                }
            }
            
            // Columns
            foreach (var highlightedFullColumn in _highlightedFullColumns)
            {
                for (int r = 0; r < _grid.GetLength(0); r++)
                {
                    var cell = _grid[r, highlightedFullColumn];
                    if (uniqueCells.Add(cell))
                        cellsToClear.Add(cell);
                }
            }
            
            if(_highlightedFullColumns.Count == 0 && _highlightedFullRows.Count == 0)
                return;

            int clearedLines = _highlightedFullRows.Count + _highlightedFullColumns.Count;
            float clearDelay = placementAnimationDuration;
            foreach (var cell in cellsToClear)
            {
                cell.ClearUsedBlock(clearDelay);
                OnBlockCleared?.Invoke(cell.WorldPosition, cell.blocksColorData, clearedLines, 
                    clearDelay + _boardModel.boardData.blockAnimationData.hidePopDuration);
                clearDelay += _boardModel.boardData.useCellsAnimationInterDelay;
            }
            
            AudioManager.Instance.PlaySound("ScoreLine");
            
            OnLinesCleared?.Invoke(clearedLines, placementAnimationDuration);
        }

        #endregion


        #region Highlight Rows and Columns

        private void ClearHighlightedRowsAndColumns()
        {
            UpdateHighlightedToRowCells(_highlightedFullRows,false);
            UpdateHighlightedToColumnCells(_highlightedFullColumns, false);
            
            _highlightedFullRows.Clear();
            _highlightedFullColumns.Clear();
        }

        #region Rows

        private void HighlightFullRows()
        {
            CalculateHighlightedFullRows();
            
            UpdateHighlightedToRowCells(_highlightedFullRows, true);
        }

        private void CalculateHighlightedFullRows()
        {
            List<int> highlightedFullRows = new List<int>();
            
            for (int r = 0; r < _grid.GetLength(0); r++)
            {
                bool isFullRow = true;
                for (int c = 0; c < _grid.GetLength(1); c++)
                {
                    if (_grid[r, c].currentState != CellState.Used && _grid[r, c].currentState != CellState.Hovered)
                    {
                        isFullRow = false;
                        break;
                    }
                }
                
                if(isFullRow)
                    highlightedFullRows.Add(r);
            }
            
            List<int> rowsToUnhighlight = _highlightedFullRows.Except(highlightedFullRows).ToList();
            UpdateHighlightedToRowCells(rowsToUnhighlight, false);
            
            _highlightedFullRows.Clear();
            _highlightedFullRows.AddRange(highlightedFullRows);
        }

        private void UpdateHighlightedToRowCells(List<int> rowsToUpdate, bool isHighlighted)
        {
            foreach (var rowToUpdateHighlight in rowsToUpdate)
            {
                for (int c = 0; c < _grid.GetLength(1); c++)
                {
                    var cell = _grid[rowToUpdateHighlight, c];
                    
                    if(isHighlighted)
                        cell.SetHighlighted();
                    else
                        cell.SetUnhighlighted();
                }
            }
        }
        
        #endregion



        #region Columns

        private void HighlightFullColumns()
        {
            CalculateHighlightFullColumns();

            UpdateHighlightedToColumnCells(_highlightedFullColumns, true);
        }
        
        private void CalculateHighlightFullColumns()
        {
            List<int> highlightedFullColumns = new List<int>();
            
            for (int c = 0; c < _grid.GetLength(1); c++)
            {
                bool isFullColumn = true;
                for (int r = 0; r < _grid.GetLength(0); r++)
                {
                    if (_grid[r, c].currentState != CellState.Used && _grid[r, c].currentState != CellState.Hovered)
                    {
                        isFullColumn = false;
                        break;
                    }
                }
                
                if(isFullColumn)
                    highlightedFullColumns.Add(c);
            }
            
            List<int> columnsToUnhighlight = _highlightedFullColumns.Except(highlightedFullColumns).ToList();
            UpdateHighlightedToColumnCells(columnsToUnhighlight, false);
            
            _highlightedFullColumns.Clear();
            _highlightedFullColumns.AddRange(highlightedFullColumns);
        }
        
        private void UpdateHighlightedToColumnCells(List<int> columnsToUpdate, bool isHighlighted)
        {
            foreach (var columnToHighlight in columnsToUpdate)
            {
                for (int r = 0; r < _grid.GetLength(0); r++)
                {
                    var cell = _grid[r, columnToHighlight];
                    
                    if(isHighlighted)
                        cell.SetHighlighted();
                    else
                        cell.SetUnhighlighted();
                }
            }
        }
        
        #endregion

        #region Polyomino blocks

        private void HighlightPolyominoBlocks(Polyomino polyomino, Vector2Int polyominoGridPos)
        {
            var polyominoShape = polyomino.blocksShape;
            List<Vector2Int> blocksToHighlight = new List<Vector2Int>();
            
            for (int r = 0; r < polyominoShape.GetLength(0); r++)
            {
                for (int c = 0; c < polyominoShape.GetLength(1); c++)
                {
                    if (polyominoShape[r, c] == 0)
                        continue;
                    
                    int rowPos = polyominoGridPos.y + r;
                    int colPos = polyominoGridPos.x + c;

                    if (_highlightedFullColumns.Contains(colPos) || _highlightedFullRows.Contains(rowPos))
                    {
                        blocksToHighlight.Add(new Vector2Int(c, r));
                    }
                }
            }
            
            polyomino.HighlightBlocks(blocksToHighlight);
        }

        #endregion
        
        #endregion
        

        #region Check if polyomino can be placed

        public bool CheckIfPolyominoCanBePlacedInAllGrid(int[,] polyominoShape)
        {
            int polyominoRows = polyominoShape.GetLength(0);
            int polyominoCols = polyominoShape.GetLength(1);

            for (int r = 0; r < _grid.GetLength(0) - polyominoRows + 1; r++)
            {
                for (int c = 0; c < _grid.GetLength(1) - polyominoCols + 1; c++)
                {
                    var gridPos = new Vector2Int(c, r);
                    (bool, List<Vector2Int>) canPlacePolyominoInPos = CanPlacePolyominoInPos(polyominoShape, gridPos);
                    
                    if(canPlacePolyominoInPos.Item1)
                        return true;
                }
            }

            return false;
        }

        #endregion


        #region Game over animation

        private void PlayGameOverAnimation()
        {
            _interactable = false;
            
            float[] fillColumnsAnimationDelays = SetFillColumnsAnimationVelocities();
            var blockColorsDirectory = ActionPhaseManager.Instance.blockColorsDirectory;
            float startDelay = _boardModel.boardData.gameOverAnimationStartDelay;

            for (int c = 0; c < _grid.GetLength(1); c++)
            {
                float currentDelay = fillColumnsAnimationDelays[c] + startDelay;
                
                for (int r = _grid.GetLength(0) - 1 ; r >= 0 ; r--)
                {
                    if (_grid[r, c].currentState != CellState.Used)
                    {
                        _grid[r, c].SetUsed(blockColorsDirectory.GetRandomBlockColor(), currentDelay);
                    }
                    
                    currentDelay += fillColumnsAnimationDelays[c];
                }
            }
        }
        
        private float[] SetFillColumnsAnimationVelocities()
        {
            float[] fillColumnsAnimationDelays = new float[_grid.GetLength(1)];

            for (int i = 0; i < fillColumnsAnimationDelays.Length; i++)
            {
                fillColumnsAnimationDelays[i] = Random.Range(_boardModel.boardData.minColumnFillVelocity, 
                    _boardModel.boardData.maxColumnFillVelocity);
            }

            return fillColumnsAnimationDelays;
        }

        #endregion
    }
}