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
        
        public void SetUp()
        {
            usedBlock.SetUp(null, 
                ActionPhaseManager.Instance.blockColorsDirectory.GetHighlightedBlockColor());
            
            HideHighlightedElements();
            SetEmptyVisuals();
        }

        #region Visual state

        #region Empty
        
        public void SetEmptyVisuals()
        {
            usedBlock.CancelAnimation();

            HideHighlightedElements();
            usedBlock.gameObject.SetActive(false);
            cellSpriteRenderer.color = emptyColor;
        }

        public void DoHideAnimation(float delay = 0f)
        {
            HideHighlightedElements();
            
            usedBlock.DoHideAnimation(delay);
            cellSpriteRenderer.color = emptyColor;
        }

        #endregion

        #region Highlighted
        
        public void SetHighlightedVisuals()
        {
            highlightedParticleSystem.gameObject.SetActive(true);
            
            highlightedAuraSpriteRenderer.gameObject.SetActive(true);
            
            sortingGroup.sortingOrder = initialSortingOrder + 1;
            
            usedBlock.Highlight();
        }
        
        public void SetUnhighlightedVisuals()
        {
            HideHighlightedElements();
            
            sortingGroup.sortingOrder = initialSortingOrder;
            
            usedBlock.Unhighlight();
        }
        
        private void HideHighlightedElements()
        {
            highlightedParticleSystem.gameObject.SetActive(false);
            highlightedAuraSpriteRenderer.gameObject.SetActive(false);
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

        #endregion

        public void SetHoveredVisuals()
        {
            cellSpriteRenderer.color = hoverColor;
        }

        #endregion

    }
}