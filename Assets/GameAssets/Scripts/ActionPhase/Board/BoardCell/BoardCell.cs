
using GameAssets.Scripts.Tools.Interfaces;
using UnityEngine;

namespace GameAssets.Scripts.ActionPhase
{
    public enum CellState
    {
        Free,
        Used,
        Hovered
    }
    
    public class BoardCell : IController
    {
        private BoardCellView _view;
        public CellState currentState { private set; get; }
        
        /// <summary>
        /// Original colors of the last block that used the cell
        /// </summary>
        public Block.BlockColorData blocksColorData { private set; get; }
        public Vector3 WorldPosition => _view.transform.position;
        

        #region Construction
        
        private BoardCell(BoardCellView view, Block.BlockAnimationData blockAnimationData)
        {
            _view = view;
            _view.SetUp(blockAnimationData);
            
            SetFree();
        }

        public class Builder
        {
            public BoardCell Build(BoardCellView view, Block.BlockAnimationData blockAnimationData)
            {
                return new BoardCell(view, blockAnimationData);
            }
        }
        
        #endregion

        #region Destruction

        public void Destroy()
        {
            
        }

        #endregion


        #region Cell states management
        
        public void SetFree()
        {
            currentState = CellState.Free;
            _view.SetEmptyVisuals();
        }

        public void ClearUsedBlock(float animationDelay = 0f)
        {
            currentState = CellState.Free;

            _view.DoHideAnimation(animationDelay);
        }

        public void SetUsed(Block.BlockColorData blocksColorData, float delay = 0f)
        {
            currentState = CellState.Used;
            this.blocksColorData = blocksColorData;
            
            if(delay == 0f)
                _view.SetUsedVisualsInstant(blocksColorData);
            else
                _view.SetUsedVisualsWithDelay(blocksColorData, delay);
        }

        /// <summary>
        /// Uses the cell with a block that comes from a dropped polyomino
        /// </summary>
        /// <param name="worldOffset">Distance from the cell to the position where the block was dropped</param>
        public void SetUsedByPlacedBlock(Block.BlockColorData blocksColorData, Vector3 worldOffset, float punchDelay)
        {
            currentState = CellState.Used;
            this.blocksColorData = blocksColorData;
            
            _view.SetPlacedBlockVisuals(blocksColorData, worldOffset, punchDelay);
        }

        public void SetHovered()
        {
            currentState = CellState.Hovered;
            
            _view.SetHoveredVisuals();
        }

        public void SetHighlighted()
        {
            _view.SetHighlightedVisuals();
        }

        public void SetUnhighlighted()
        {
            if (currentState == CellState.Free)
                _view.SetEmptyVisuals();
            else if (currentState == CellState.Used)
                _view.SetUnhighlightedVisuals();
        }

        #endregion

        /*public void UpdateVisualState(VisualCellState visualState, float setVisualStateDelay = 0f)
        {
            if(_setVisualStateWithDelayCoroutine != null)
                StopCoroutine(_setVisualStateWithDelayCoroutine);
            
            if(setVisualStateDelay == 0f)
            {
                view.SetVisualState(visualState);
            }
            else
            {
                _setVisualStateWithDelayCoroutine = StartCoroutine(SetVisualStateWithDelay(visualState, setVisualStateDelay));
            }
        }

        public IEnumerator SetVisualStateWithDelay(VisualCellState visualState, float setVisualStateDelay)
        {
            yield return new WaitForSeconds(setVisualStateDelay);
            
            view.SetVisualState(visualState);
            
            _setVisualStateWithDelayCoroutine = null;
        }*/
        
    }
}