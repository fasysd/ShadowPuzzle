using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class PuzzleBlockSlot
{
    [SerializeField] private PuzzleBlockController _puzzleBlockPrefab;
    [SerializeField, Min(1)] private int _quantity;

    public PuzzleBlockController PuzzleBlockPrefab => _puzzleBlockPrefab;
    public int Quantity => _quantity;

    public PuzzleBlockController InitializePrefab()
    {
        return GameObject.Instantiate(_puzzleBlockPrefab);
    }

    public bool TryGet()
    {
        if (_quantity <= 0)
            return false;

        _quantity = _quantity - 1;
        return true;
    }

    public void Return()
    {
        _quantity++;
    }
}

public class PuzzleBlockManager : MonoBehaviour
{
    [SerializeField] private List<PuzzleBlockSlot> _inventory;
    [SerializeField] private Vector3Int _minPos;
    [SerializeField] private Vector3Int _maxPos;
    [SerializeField] private float _cellSize;
    [SerializeField] private List<PuzzleBlockController> _startBlock;

    public Vector3Int MinPos => _minPos;
    public Vector3Int MaxPos => _maxPos;
    public float CellSize => _cellSize;
    public bool IsPreviewingBlock => _isPreviewingBlock;

    private Dictionary<Vector3Int, PuzzleBlockController> _gridPuzzleBlock = new();
    private List<PuzzleBlockController> _previewBlock = new();
    private bool _isPreviewingBlock = false;
    private PuzzleBlockController _blockPreviewing;

    private void Awake()
    {
        for (int i = 0; i < _inventory.Count; i++)
        {
            _previewBlock.Add(_inventory[i].InitializePrefab());
            _previewBlock[i].InitializePreviewBlock(i, this);
            _previewBlock[i].gameObject.SetActive(false);
        }

        foreach (var item in _startBlock)
        {
            if(!_gridPuzzleBlock.TryAdd(item.GridPos, item))
            {
                Debug.LogWarning("Trùng grid pos!!!");
            }
        }
    }

    public PuzzleBlockController GetPuzzleBlockWithGridPos(Vector3Int gridPos)
    {
        if (!_gridPuzzleBlock.ContainsKey(gridPos))
        {
            Debug.LogWarning("Block không tồn tại");
            return null;
        }

        if (!IsInsideGrid(gridPos))
        {
            Debug.LogWarning("Vượt quá phạm vi đặt khối!!!");
            return null;
        }

        return _gridPuzzleBlock[gridPos];
    }

    public void PreviewBlockWithSourceBlockAndFace(int id, Vector3Int sourceBlockGridPos, BlockFace souceFace)
    {
        if (!_gridPuzzleBlock.ContainsKey(sourceBlockGridPos))
        {
            Debug.LogWarning("Block nguồn không tồn tại");
            return;
        }
        Vector3Int newGridPos = _gridPuzzleBlock[sourceBlockGridPos].GridPos + PuzzleBlockController.GetFaceDirectionInt(_gridPuzzleBlock[sourceBlockGridPos].GetWorldFace(souceFace));

        if (id < 0 || id >= _inventory.Count)
        {
            Debug.LogWarning("Khối không tồn tại!!!");
            return;
        }

        if (!IsInsideGrid(newGridPos))
        {
            Debug.LogWarning("Vượt quá phạm vi đặt khối!!!");
            return;
        }

        if (_blockPreviewing == null)
        {
            _blockPreviewing = _previewBlock[id];
            _blockPreviewing.gameObject.SetActive(true);
            _blockPreviewing.PreviewBlock(newGridPos);
        }
        else if(_blockPreviewing.BlockID != id)
        {
            _blockPreviewing.gameObject.SetActive(false);
            _blockPreviewing = _previewBlock[id];
            _blockPreviewing.gameObject.SetActive(true);
            _blockPreviewing.PreviewBlock(newGridPos);
        }
        else if (_blockPreviewing.GridPos != newGridPos)
        {
            _blockPreviewing.PreviewBlock(newGridPos);
        }
    }

    public void StopPreviewingBlock()
    {
        if(_blockPreviewing != null)
        {
            _blockPreviewing.gameObject.SetActive(false);
            _blockPreviewing = null;
        }
    }

    public PuzzleBlockController PlaceBlockWithSourceBlockAndFace(int id, Vector3Int sourceBlockGridPos, BlockFace souceFace)
    {
        if (!_gridPuzzleBlock.ContainsKey(sourceBlockGridPos))
        {
            Debug.LogWarning("Block nguồn không tồn tại");
            return null;
        }
        Vector3Int newGridPos = _gridPuzzleBlock[sourceBlockGridPos].GridPos + PuzzleBlockController.GetFaceDirectionInt(_gridPuzzleBlock[sourceBlockGridPos].GetWorldFace(souceFace));

        return PlaceBlockWithGridPos(id, newGridPos);
    }

    public PuzzleBlockController PlaceBlockWithBlockData(PuzzleBlockData blockData)
    {
        var resultBlock = PlaceBlockWithGridPos(blockData.BlockID, blockData.GridPos);
        if (resultBlock != null)
            resultBlock.transform.rotation = blockData.Rotation;
        return resultBlock;
    }

    public PuzzleBlockController PlaceBlockWithGridPos(int id, Vector3Int gridPos)
    {
        if (_gridPuzzleBlock.ContainsKey(gridPos))
        {
            Debug.LogWarning("Block đã tồn tại!!!");
            return null;
        }

        if (id < 0 || id >= _inventory.Count)
        {
            Debug.LogWarning("Khối không tồn tại!!!");
            return null;
        }

        if (!IsInsideGrid(gridPos))
        {
            Debug.LogWarning("Vượt quá phạm vi đặt khối!!!");
            return null;
        }

        if (_inventory[id].TryGet())
        {
            var newBlock = _inventory[id].InitializePrefab();
            if (newBlock != null)
            {
                newBlock.Initialize(id, this, gridPos);
                _gridPuzzleBlock.Add(newBlock.GridPos, newBlock);
                newBlock.PlaceBlock();

                return newBlock;
            }
            return null;
        }
        else
        {
            Debug.LogWarning("Block không còn hoặc không tồn tại!!!");
            return null;
        }
    }

    public bool TryRecallPuzzleBlockWithGridPos(Vector3Int gridPos)
    {
        if (!_gridPuzzleBlock.ContainsKey(gridPos))
        {
            Debug.LogWarning("Block không tồn tại");
            return false;
        }

        var block = _gridPuzzleBlock[gridPos];
        if (block.IsStartBlock)
        {
            Debug.LogWarning("Không thể thu hồi Khối khởi đầu!!!");
            return false;
        }

        _inventory[block.BlockID].Return();
        _gridPuzzleBlock.Remove(gridPos);
        block.RecallBlock();

        Queue<Vector3Int> queueBlock = new Queue<Vector3Int>();
        HashSet<Vector3Int> checkedBlock = new HashSet<Vector3Int>();
        foreach (var item in _startBlock)
        {
            queueBlock.Enqueue(item.GridPos);
            checkedBlock.Add(item.GridPos);
        }
        while (queueBlock.Count > 0)
        {
            PuzzleBlockController checkBlock = _gridPuzzleBlock[queueBlock.Dequeue()];
            List<Vector3Int> neighbor = new List<Vector3Int>() {
                checkBlock.GridPos + Vector3Int.forward,
                checkBlock.GridPos + Vector3Int.back,
                checkBlock.GridPos + Vector3Int.up,
                checkBlock.GridPos + Vector3Int.down,
                checkBlock.GridPos + Vector3Int.left,
                checkBlock.GridPos + Vector3Int.right,
            };
            foreach (var item in neighbor)
            {
                if (_gridPuzzleBlock.ContainsKey(item) && !checkedBlock.Contains(item))
                {
                    queueBlock.Enqueue(item);
                    checkedBlock.Add(item);
                }
            }
        }

        List<PuzzleBlockController> deletingBlock = new();
        foreach (var itemKey in _gridPuzzleBlock.Keys)
        {
            if (!checkedBlock.Contains(itemKey))
            {
                deletingBlock.Add(_gridPuzzleBlock[itemKey]);
            }
        }
        foreach (var item in deletingBlock)
        {
            _inventory[item.BlockID].Return();
            _gridPuzzleBlock.Remove(item.GridPos);
            item.RecallBlock();
        }
        return true;
    }

    public bool TryRecallPuzzleBlockWithGridPos(Vector3Int gridPos, out List<PuzzleBlockData> deletedBlockDataList)
    {
        deletedBlockDataList = null;
        if (!_gridPuzzleBlock.ContainsKey(gridPos))
        {
            Debug.LogWarning("Block không tồn tại");
            return false;
        }

        var block = _gridPuzzleBlock[gridPos];
        if(block.IsStartBlock)
        {
            Debug.LogWarning("Không thể thu hồi Khối khởi đầu!!!");
            return false;
        }

        deletedBlockDataList = new();
        PuzzleBlockData oldBlockData = block.GetData();

        _inventory[block.BlockID].Return();
        _gridPuzzleBlock.Remove(gridPos);
        block.RecallBlock();

        Queue<Vector3Int> queueBlock = new Queue<Vector3Int>();
        HashSet<Vector3Int> checkedBlock = new HashSet<Vector3Int>();
        foreach (var item in _startBlock)
        {
            queueBlock.Enqueue(item.GridPos);
            checkedBlock.Add(item.GridPos);
        }
        while (queueBlock.Count > 0)
        {
            PuzzleBlockController checkBlock = _gridPuzzleBlock[queueBlock.Dequeue()];
            List<Vector3Int> neighbor = new List<Vector3Int>() { 
                checkBlock.GridPos + Vector3Int.forward,
                checkBlock.GridPos + Vector3Int.back,
                checkBlock.GridPos + Vector3Int.up,
                checkBlock.GridPos + Vector3Int.down,
                checkBlock.GridPos + Vector3Int.left,
                checkBlock.GridPos + Vector3Int.right,
            };
            foreach (var item in neighbor)
            {
                if(_gridPuzzleBlock.ContainsKey(item) && !checkedBlock.Contains(item))
                {
                    queueBlock.Enqueue(item);
                    checkedBlock.Add(item);
                }
            }
        }
        foreach (var itemKey in _gridPuzzleBlock.Keys)
        {
            if (!checkedBlock.Contains(itemKey))
            {
                deletedBlockDataList.Add(_gridPuzzleBlock[itemKey].GetData());
            }
        }
        foreach (var item in deletedBlockDataList)
        {
            var deleteBlock = _gridPuzzleBlock[item.GridPos];
            _inventory[deleteBlock.BlockID].Return();
            _gridPuzzleBlock.Remove(deleteBlock.GridPos);
            deleteBlock.RecallBlock();
        }
        deletedBlockDataList.Add(oldBlockData);

        return true;
    }



    private bool IsInsideGrid(Vector3Int gridPos)
    {
        return gridPos.x >= _minPos.x &&
               gridPos.y >= _minPos.y &&
               gridPos.z >= _minPos.z &&
               gridPos.x <= _maxPos.x &&
               gridPos.y <= _maxPos.y &&
               gridPos.z <= _maxPos.z;
    }
}
