using UnityEngine;
using UnityEngine.Rendering;

namespace GameAssets.Scripts.ActionPhase
{
    public class BoardCellView : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer cellSpriteRenderer;
        [SerializeField] private Block usedBlock;
        
        [Space(10)]
        [Header("Visual states")]
        [Header("Empty")]
        [SerializeField] private Color emptyColor;
        [SerializeField] private int initialSortingOrder;
        [Header("Hover")]
        [SerializeField] private Color hoverColor;
        [Header("Highlighted")]
        [SerializeField] private SpriteRenderer highlightedAuraSpriteRenderer;
        [SerializeField] private ParticleSystem highlightedParticleSystem;
        [SerializeField] private SortingGroup sortingGroup;
        [Header("Placing")]
        [SerializeField] private SortingGroup blockSortingGroup;
        [Tooltip("Order over the board while the block moves to its cell, so the other cells don't cover it")]
        [SerializeField] private int placingSortingOrder = 11;
        
        private int _blockInitialSortingOrder;
        
        public void SetUp(Block.BlockAnimationData blockAnimationData)
        {
            usedBlock.SetUp(null, 
                ActionPhaseManager.Instance.blockColorsDirectory.GetHighlightedBlockColor(), blockAnimationData);
            
            _blockInitialSortingOrder = blockSortingGroup.sortingOrder;
            
            HideHighlightedElements();
            SetEmptyVisuals();
        }

        #region Visual state

        #region Empty
        
        public void SetEmptyVisuals()
        {
            HideHighlightedElements();
            cellSpriteRenderer.color = emptyColor;
            
            // The cell can be hovered while its scored block is still disappearing, so let it finish
            if (usedBlock.IsHiding)
                return;
            
            usedBlock.CancelAnimation();
            usedBlock.gameObject.SetActive(false);
        }

        public void DoHideAnimation(float delay = 0f)
        {
            HideHighlightedElements();
            
            // The blocks that have just been placed keep the same color as the rest of the scored line
            usedBlock.Highlight();
            usedBlock.DoHideAnimation(delay);
            cellSpriteRenderer.color = emptyColor;
        }

        #endregion

        #region Highlighted
        
        public void SetHighlightedVisuals()
        {
            SetHighlightedParticlesEmission(true);
            
            highlightedAuraSpriteRenderer.gameObject.SetActive(true);
            
            sortingGroup.sortingOrder = initialSortingOrder + 1;
            
            if (!usedBlock.IsHiding)
                usedBlock.Highlight();
        }
        
        public void SetUnhighlightedVisuals()
        {
            HideHighlightedElements();
            
            usedBlock.Unhighlight();
        }
        
        private void HideHighlightedElements()
        {
            SetHighlightedParticlesEmission(false);
            highlightedAuraSpriteRenderer.gameObject.SetActive(false);
            
            sortingGroup.sortingOrder = initialSortingOrder;
        }

        // Only the emission changes, so the particles that are alive finish their animation. The hovered cells are 
        // unhighlighted and highlighted again in each drag event, and this way the particle system is not restarted
        private void SetHighlightedParticlesEmission(bool isEmitting)
        {
            var emission = highlightedParticleSystem.emission;
            emission.enabled = isEmitting;
        }

        #endregion

        #region Used
        
        public void SetUsedVisualsInstant(Block.BlockColorData blocksColorData)
        {
            SetUsedVisuals(blocksColorData);
        }
        
        public void SetUsedVisualsWithDelay(Block.BlockColorData blocksColorData, float delay)
        {
            SetUsedVisuals(blocksColorData, delay);
        }

        private void SetUsedVisuals(Block.BlockColorData blocksColorData, float delay = 0f)
        {
            HideHighlightedElements();
            
            usedBlock.gameObject.SetActive(true);
            usedBlock.SetBlockColors(blocksColorData);
            usedBlock.DoShowAnimation(delay);
        }
        
        public void SetPlacedBlockVisuals(Block.BlockColorData blocksColorData, Vector3 worldOffset, float punchDelay)
        {
            HideHighlightedElements();
            cellSpriteRenderer.color = emptyColor;
            
            usedBlock.gameObject.SetActive(true);
            usedBlock.SetBlockColors(blocksColorData);
            usedBlock.DoPlaceAnimation(worldOffset, punchDelay, ResetBlockSorting);
            
            blockSortingGroup.sortAtRoot = true;
            blockSortingGroup.sortingOrder = placingSortingOrder;
        }

        private void ResetBlockSorting()
        {
            // The animation can be killed because the scene is being unloaded
            if (blockSortingGroup == null)
                return;
            
            blockSortingGroup.sortAtRoot = false;
            blockSortingGroup.sortingOrder = _blockInitialSortingOrder;
        }

        #endregion

        public void SetHoveredVisuals()
        {
            cellSpriteRenderer.color = hoverColor;
        }

        #endregion

    }
}