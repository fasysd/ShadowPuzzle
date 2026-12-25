using System;
using System.Collections.Generic;
using UnityEngine;
using static Unity.Collections.AllocatorManager;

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

    public void Get()
    {
        if (_quantity <= 0)
            return;

        _quantity--;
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
    Dictionary<Vector3Int, PuzzleBlockController> _gridPuzzleBlock = new();

    private void Awake()
    {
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

    public PuzzleBlockController PlaceBlockWithSourceBlockAndFace(int id, Vector3Int sourceBlockGridPos, BlockFace souceFace)
    {
        if (!_gridPuzzleBlock.ContainsKey(sourceBlockGridPos))
        {
            Debug.LogWarning("Block nguồn không tồn tại");
            return null;
        }

        Vector3Int newGridPos = _gridPuzzleBlock[sourceBlockGridPos].GridPos + PuzzleBlockController.GetFaceDirectionInt(souceFace);
        if (!IsInsideGrid(newGridPos))
        {
            Debug.LogWarning("Vượt quá phạm vi đặt khối!!!");
            return null;
        }

        if(id < 0 || id >= _inventory.Count)
        {
            Debug.LogWarning("Khối không tồn tại!!!");
            return null;
        }

        var newBlock = _inventory[id].InitializePrefab();
        if (newBlock != null)
        {
            newBlock.Initialize(id, this, newGridPos);

            _gridPuzzleBlock.Add(newBlock.GridPos, newBlock);

            return newBlock;
        }
        else
        {
            Debug.LogWarning("Block không còn hoặc không tồn tại!!!");
            return null;
        }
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

        var newBlock = _inventory[id].InitializePrefab();
        if (newBlock != null)
        {
            newBlock.Initialize(id, this, gridPos);
            _gridPuzzleBlock.Add(newBlock.GridPos, newBlock);

            return newBlock;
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
        if(block.IsStartBlock)
        {
            Debug.LogWarning("Không thể thu hồi Khối khởi đầu!!!");
            return false;
        }

        _inventory[block.BlockID].Return();
        _gridPuzzleBlock.Remove(gridPos);
        Destroy(block.gameObject);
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
