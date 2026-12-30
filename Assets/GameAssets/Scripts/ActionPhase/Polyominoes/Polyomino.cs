using System;
using System.Collections.Generic;
using DG.Tweening;
using GameAssets.Scripts.Managers.Audio;
using GameAssets.Scripts.Tools;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.Serialization;

namespace GameAssets.Scripts.ActionPhase
{
    public class Polyomino : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        [FormerlySerializedAs("cellsContainer")] [SerializeField] Transform blockContainer;
        public Transform BlockContainerTransform => blockContainer;
        [Tooltip("Parent of the blocks. Only for visual animations, the drag and the board use the blockContainer")]
        [SerializeField] Transform visualContainer;
        
        [SerializeField] BoxCollider2D boxCollider;
        [SerializeField] SortingGroup sortingGroup;
        
        [SerializeField] Vector2 scaleOnDesk;
        [SerializeField] Vector2 scaleOnDrag;

        private int _initialLayerOrder;
        

        public int[,] blocksShape { private set; get; }
        
        private Block[,] _blocks;
        private uint _blocksCount;
        
        public Block.BlockColorData blocksColorData { private set; get; }
        
        private DeskData _deskData;
        
        private Camera _mainCam;
        
        
        private bool _isOnDrag;
        private bool _canBeDropped;
        private Tween _scaleTween;
        private Tween _returnTween;
        private Tween _visualRotationTween;
        
        public static event Action<Polyomino> OnPolyominoSuccessfullyPlaced;

        private void OnDestroy()
        {
            _scaleTween?.Kill();
            _returnTween?.Kill();
            _visualRotationTween?.Kill();
        }

        public void SetUp(int[,] blocksShape, Block.BlockColorData blockColorData, DeskData deskData)
        {
            _deskData = deskData;
            this.blocksShape = blocksShape;
            this.blocksColorData = blockColorData;
            _initialLayerOrder = sortingGroup.sortingOrder;

            //SetColliderDimensions(blocksShape);
            
            CreateBlocks(blocksShape, blockColorData);
            
            if (Camera.main != null && Camera.main.GetComponent<PhysicsRaycaster>() == null)
                Log.Error("Polyomino", "Main camera doesn't have a PhysicsRaycaster component, which is required for the drag and drop system to work");
            else
                _mainCam = Camera.main;
            
            ChangeScale(scaleOnDesk);
        }

        private void SetColliderDimensions(int[,] blocksShape)
        {
            var blockRect = ActionPhaseManager.Instance.BlockSize;
            
            float width = blocksShape.GetLength(1) * blockRect.x;
            float height = blocksShape.GetLength(0) * blockRect.y;
            
            boxCollider.size = new Vector2(width, height);
        }


        private void CreateBlocks(int[,] blocksShape, Block.BlockColorData blockColorData)
        {
            _blocks = new Block[blocksShape.GetLength(0), blocksShape.GetLength(1)];
            _blocksCount = 0;
            
            var blockSize = ActionPhaseManager.Instance.BlockSize;
            Vector2 polyominoCenter = new Vector2(blockSize.x * blocksShape.GetLength(1) / 2f, 
                blockSize.y * blocksShape.GetLength(0) / 2f);
            Vector2 blockCenter = new Vector2(blockSize.x / 2f, blockSize.y / 2f);

            var apManager = ActionPhaseManager.Instance;
            
            for (int r = 0; r < blocksShape.GetLength(0); r++)
            {
                for (int c = 0; c < blocksShape.GetLength(1); c++)
                {
                    if(blocksShape[r, c] == 0)
                        continue;
                    
                    var newBlock = apManager.blockFactory.CreateBlock(visualContainer, blockColorData, 
                        apManager.blockColorsDirectory.GetHighlightedBlockColor());
                    
                    var blockTransform = newBlock.GetComponent<Transform>();
                    
                    blockTransform.localPosition = new Vector3(c * blockSize.x - polyominoCenter.x + blockCenter.x, 
                        -r * blockSize.y + polyominoCenter.y - blockCenter.y, 0f);

                    _blocks[r, c] = newBlock;
                    _blocksCount++;
                }
            }
        }

        public Vector3 GetTopLeftBlockPosition()
        {
            var blockSize = ActionPhaseManager.Instance.BlockSize;
            
            Vector2 polyominoCenter = blockContainer.position;
            Vector2 blockCenter = new Vector2(blockSize.x / 2f, blockSize.y / 2f);
            
            var topLeftBlockPosition = new Vector3(polyominoCenter.x - blocksShape.GetLength(1) * blockSize.x / 2f + blockCenter.x, 
                polyominoCenter.y + blocksShape.GetLength(0) * blockSize.y / 2f - blockCenter.y, 0f);
            
            return topLeftBlockPosition;
        }
        
        #region Drag and Drop
    
        public void OnBeginDrag(PointerEventData eventData)
        {
            if (!ActionPhaseManager.Instance.desk.TryStartDrag(this))
            {
                // Cancel the drag of this pointer, so it doesn't receive the OnDrag and OnEndDrag events
                eventData.pointerDrag = null;
                return;
            }
            
            _isOnDrag = true;
            _canBeDropped = false;
            _returnTween?.Kill();
            
            AudioManager.Instance.PlaySound("DragPolyomino");
            
            SetSortingGroupOrder(sortingGroup.sortingOrder + 1);

            ChangeScale(scaleOnDrag);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if(!_isOnDrag)
                return;
            
            SetInPointerPosition(eventData);
            DoDragTiltAnimation(eventData);

            _canBeDropped = CheckIfCanBeDropped();
        }

        private void SetInPointerPosition(PointerEventData eventData)
        {
            Vector3 worldPos = _mainCam.ScreenToWorldPoint(eventData.position);
            worldPos.z = 0;

            blockContainer.position = worldPos + (Vector3)_deskData.polyominoHoverExtraDistance;
        }

        private bool CheckIfCanBeDropped()
        {
            bool canBeDropped = ActionPhaseManager.Instance.board.HoverByPolyomino(this);
            
            return canBeDropped;
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            if(!_isOnDrag)
                return;
            
            _isOnDrag = false;
            ActionPhaseManager.Instance.desk.EndDrag(this);
            ResetSortingGroupOrder();
            
            if (!_canBeDropped)
            {
                _returnTween?.Kill();
                _returnTween = blockContainer.DOLocalMove(Vector3.zero, _deskData.returnDuration)
                    .SetEase(Ease.OutBack)
                    .SetLink(gameObject);
                DoReturnShakeAnimation();
                ActionPhaseManager.Instance.board.ClearHoveredCells();
                
                AudioManager.Instance.PlaySound("ReturnPolyomino");
                
                ChangeScale(scaleOnDesk);
                
                return;
            }
            
            ActionPhaseManager.Instance.board.PlacePolyominoInLastHoveredPos(this);
            
            AudioManager.Instance.PlaySound("PlacePolyomino");
            
            OnPolyominoSuccessfullyPlaced?.Invoke(this);
        }

        #endregion

        #region Manage sorting group

        private void SetSortingGroupOrder(int order)
        {
            sortingGroup.sortingOrder = order;
        }

        private void ResetSortingGroupOrder()
        {
            sortingGroup.sortingOrder = _initialLayerOrder;
        }

        #endregion

        private void ChangeScale(Vector2 scale)
        {
            _scaleTween?.Kill();
            _scaleTween = blockContainer.DOScale(scale, _deskData.scaleDuration)
                .SetEase(Ease.OutBack)
                .SetLink(gameObject);
        }

        #region Visual animations

        // Leans the blocks against the movement and recovers when the pointer stops
        private void DoDragTiltAnimation(PointerEventData eventData)
        {
            if (Time.unscaledDeltaTime <= 0f)
                return;
            
            float worldUnitsPerPixel = _mainCam.orthographicSize * 2f / _mainCam.pixelHeight;
            float horizontalSpeed = eventData.delta.x * worldUnitsPerPixel / Time.unscaledDeltaTime;
            float tiltAngle = Mathf.Clamp(-horizontalSpeed * _deskData.dragTiltFactor, 
                -_deskData.dragTiltMaxAngle, _deskData.dragTiltMaxAngle);
            
            _visualRotationTween?.Kill();
            _visualRotationTween = DOTween.Sequence()
                .SetLink(gameObject)
                .Append(visualContainer.DOLocalRotate(new Vector3(0f, 0f, tiltAngle), _deskData.dragTiltDuration)
                    .SetEase(Ease.OutQuad))
                .Append(visualContainer.DOLocalRotate(Vector3.zero, _deskData.dragTiltRecoverDuration)
                    .SetEase(Ease.OutBack));
        }

        private void DoReturnShakeAnimation()
        {
            _visualRotationTween?.Kill();
            visualContainer.localRotation = Quaternion.identity;
            _visualRotationTween = visualContainer.DOPunchRotation(new Vector3(0f, 0f, _deskData.returnShakeAngle), 
                    _deskData.returnShakeDuration, 8)
                .SetLink(gameObject);
        }

        #endregion

        public uint GetBlocksCount()
        {
            return _blocksCount;
        }

        #region Highlight

        public void HighlightBlocks(List<Vector2Int> blocksCoordinates)
        {
            foreach (var blockCoordinate in blocksCoordinates)
            {
                int c = blockCoordinate.x;
                int r = blockCoordinate.y;
                
                _blocks[r, c].Highlight();
            }
        }

        public void UnhighlightAllBlocks()
        {
            for (int r = 0; r < _blocks.GetLength(0); r++)
            {
                for (int c = 0; c < _blocks.GetLength(1); c++)
                {
                    if(_blocks[r, c] == null)
                        continue;
                    
                    _blocks[r, c].Unhighlight();
                }
            }
        }

        #endregion
    }
}