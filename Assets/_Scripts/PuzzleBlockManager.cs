using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

[Serializable]
public class PuzzleBlockSlot
{
    [SerializeField] private PuzzleBlockDataSO _puzzleBlockData;
    [SerializeField, Min(1)] private int _quantity;

    public PuzzleBlockDataSO PuzzleBlockData => _puzzleBlockData;
    public int Quantity => _quantity;

    public PuzzleBlockController InitializePrefab()
    {
        return GameObject.Instantiate(_puzzleBlockData.Prefab).GetComponent<PuzzleBlockController>();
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
    private static List<Vector3Int> _Neighbor = new List<Vector3Int>() {
        Vector3Int.forward,
        Vector3Int.back,
        Vector3Int.up,
        Vector3Int.down,
        Vector3Int.left,
        Vector3Int.right,
    };

    [SerializeField] private List<PuzzleBlockSlot> _inventory;
    [SerializeField] private Vector3Int _minPos;
    [SerializeField] private Vector3Int _maxPos;
    [SerializeField] private float _cellSize;
    [SerializeField] private PlaceableBlockHitBox _placeableBlockHitBoxPrefab;
    [SerializeField] private VoidEventChannelSO _onAllPuzzleBlockStable;
    [SerializeField] private ObjectEventChannelSO _onAnyPuzzleBlockStable;
    [SerializeField] private ObjectEventChannelSO _onAnyPuzzleBlockUnstable;

    public List<PuzzleBlockSlot> Inventory => _inventory;
    public Vector3Int MinPos => _minPos;
    public Vector3Int MaxPos => _maxPos;
    public float CellSize => _cellSize;
    public bool IsPreviewingBlock => _isPreviewingBlock;
    public bool IsAllPuzzleBlockStable => _unstablePuzzleBlock.Count == 0;

    private Dictionary<Vector3Int, PuzzleBlockController> _gridPuzzleBlock = new();
    private List<PuzzleBlockController> _previewBlock = new();
    private bool _isPreviewingBlock = false;
    private PuzzleBlockController _blockPreviewing;

    private HashSet<Vector3Int> _activePlaceableBlockHitBox = new();
    private List<PlaceableBlockHitBox> _placeableBlockHitBoxPool = new();
    private HashSet<Vector3Int> _unstablePuzzleBlock = new();
    private Transform _puzzleBlockContainer, _placeableHitboxContainer;
    private List<PuzzleBlockController> _startBlock;


    private void Awake()
    {
        _puzzleBlockContainer = new GameObject("Puzzle Block Container").transform;
        _placeableHitboxContainer = new GameObject("Placeable Hitbox Container").transform;
        _startBlock = FindObjectsByType<PuzzleBlockController>().ToList();
        foreach (var item in _startBlock)
        {
            item.transform.SetParent(_puzzleBlockContainer);
            var pos = item.transform.position;
            var gridPos = new Vector3Int(Mathf.RoundToInt(pos.x), Mathf.RoundToInt(pos.y), Mathf.RoundToInt(pos.z));
            item.Initialize(0, this, gridPos);
            item.PlaceBlock();

            _gridPuzzleBlock.TryAdd(item.GridPos, item);
        }

        for (int i = 0; i < _inventory.Count; i++)
        {
            _previewBlock.Add(_inventory[i].InitializePrefab());
            _previewBlock[i].InitializePreviewBlock(i, this);
            _previewBlock[i].gameObject.SetActive(false);
        }
    }

    private void OnEnable()
    {
        _onAnyPuzzleBlockStable.OnEventRaised += HandleOnAnyPuzzleBlockStable;
        _onAnyPuzzleBlockUnstable.OnEventRaised += HandleOnAnyPuzzleBlockUnstable;
    }

    private void OnDisable()
    {
        _onAnyPuzzleBlockStable.OnEventRaised -= HandleOnAnyPuzzleBlockStable;
        _onAnyPuzzleBlockUnstable.OnEventRaised -= HandleOnAnyPuzzleBlockUnstable;
    }

    /// <summary>
    /// Trả về ID cao nhất của PlaceBlockID trong màn, có thể xác định ID hợp lệ hoặc số lượng loại Block được chọn
    /// </summary>
    /// <returns></returns>
    public int GetMaxPlaceBlockID()
    {
        return _inventory.Count - 1;
    }

    public PuzzleBlockController GetPuzzleBlock(Vector3Int gridPos)
    {
        if (!IsInsideGrid(gridPos))
        {
            Debug.LogWarning("Vượt quá phạm vi đặt khối!!!");
            return null;
        }

        if (!_gridPuzzleBlock.ContainsKey(gridPos))
        {
            Debug.LogWarning("Block không tồn tại");
            return null;
        }

        return _gridPuzzleBlock[gridPos];
    }

    public void ShowPlaceableHitbox()
    {
        RefreshPlaceableBlockHitBox();
    }

    public void HidePlaceableHitbox()
    {
        foreach (var item in _placeableBlockHitBoxPool)
        {
            if(item.gameObject.activeSelf)
                item.gameObject.SetActive(false);
        }
    }

    public void PreviewBlock(int id, Vector3Int gridPos)
    {
        if (_gridPuzzleBlock.ContainsKey(gridPos))
        {
            Debug.LogWarning("Block đã tồn tại");
            return;
        }

        if (id < 0 || id >= _inventory.Count)
        {
            Debug.LogWarning("Khối không tồn tại!!!");
            return;
        }

        if (!IsInsideGrid(gridPos))
        {
            Debug.LogWarning("Vượt quá phạm vi đặt khối!!!");
            return;
        }

        if (_blockPreviewing == null)
        {
            _blockPreviewing = _previewBlock[id];
            _blockPreviewing.gameObject.SetActive(true);
            _blockPreviewing.PreviewBlock(gridPos);
        }
        else if (_blockPreviewing.BlockID != id)
        {
            _blockPreviewing.gameObject.SetActive(false);
            _blockPreviewing = _previewBlock[id];
            _blockPreviewing.gameObject.SetActive(true);
            _blockPreviewing.PreviewBlock(gridPos);
        }
        else if (_blockPreviewing.GridPos != gridPos)
        {
            _blockPreviewing.PreviewBlock(gridPos);
        }
    }

    public void StopPreviewingBlock()
    {
        if (_blockPreviewing != null)
        {
            _blockPreviewing.gameObject.SetActive(false);
            _blockPreviewing = null;
        }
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
                newBlock.transform.SetParent(_puzzleBlockContainer);
                RecallPlaceableBlockHitBox(newBlock.GridPos);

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
        if (_startBlock.Contains(block))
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
            foreach (var item in _Neighbor)
            {
                Vector3Int neighborPos = checkBlock.GridPos + item;
                if (_gridPuzzleBlock.ContainsKey(neighborPos) && !checkedBlock.Contains(neighborPos))
                {
                    queueBlock.Enqueue(neighborPos);
                    checkedBlock.Add(neighborPos);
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
        if (_startBlock.Contains(block))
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
            foreach (var item in _Neighbor)
            {
                Vector3Int neighborPos = checkBlock.GridPos + item;
                if (_gridPuzzleBlock.ContainsKey(neighborPos) && !checkedBlock.Contains(neighborPos))
                {
                    queueBlock.Enqueue(neighborPos);
                    checkedBlock.Add(neighborPos);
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

    private PlaceableBlockHitBox GetPlaceableBlockHitBox()
    {
        foreach (var item in _placeableBlockHitBoxPool)
        {
            if (!item.gameObject.activeSelf)
            {
                return item;
            }
        }

        PlaceableBlockHitBox result = GameObject.Instantiate(_placeableBlockHitBoxPrefab, _placeableHitboxContainer);
        _placeableBlockHitBoxPool.Add(result);
        result.gameObject.SetActive(false);
        for (int i = 0; i < 5; i++)
        {
            _placeableBlockHitBoxPool.Add(GameObject.Instantiate(_placeableBlockHitBoxPrefab, _placeableHitboxContainer));
            _placeableBlockHitBoxPool[_placeableBlockHitBoxPool.Count - 1].gameObject.SetActive(false);
        }

        return result;
    }

    private void RecallPlaceableBlockHitBox(Vector3Int gridPos)
    {
        if (_activePlaceableBlockHitBox.Contains(gridPos))
        {
            foreach (var item in _placeableBlockHitBoxPool)
            {
                if(item.gameObject.activeSelf && item.GridPos == gridPos)
                {
                    _activePlaceableBlockHitBox.Remove(gridPos);
                    item.gameObject.SetActive(false);
                }
            }
        }
    }

    private void RecallPlaceableBlockHitBox(PlaceableBlockHitBox placeableBlockHitBox)
    {
        if (_activePlaceableBlockHitBox.Contains(placeableBlockHitBox.GridPos))
        {
            _activePlaceableBlockHitBox.Remove(placeableBlockHitBox.GridPos);
            placeableBlockHitBox.gameObject.SetActive(false);
        }
    }

    private void SpawnPlaceableBlockHitBox(PuzzleBlockController puzzleBlockController)
    {
        if (_gridPuzzleBlock.ContainsKey(puzzleBlockController.GridPos))
        {
            foreach (var item in _Neighbor)
            {
                Vector3Int neighborPos = puzzleBlockController.GridPos + item;
                if (IsInsideGrid(neighborPos) && !_gridPuzzleBlock.ContainsKey(neighborPos) && !_activePlaceableBlockHitBox.Contains(neighborPos))
                {
                    _activePlaceableBlockHitBox.Add(neighborPos);

                    var hitbox = GetPlaceableBlockHitBox();
                    hitbox.gameObject.SetActive(true);
                    hitbox.SetGridPos(neighborPos, _cellSize);
                }
            }
        }
    }

    private void RefreshPlaceableBlockHitBox()
    {
        foreach (var item in _placeableBlockHitBoxPool)
        {
            RecallPlaceableBlockHitBox(item);
        }

        _activePlaceableBlockHitBox.Clear();

        foreach (var block in _gridPuzzleBlock.Values)
        {
            SpawnPlaceableBlockHitBox(block);
        }
    }

    private void HandleOnAnyPuzzleBlockStable(object value)
    {
        PuzzleBlockController block = value as PuzzleBlockController;
        if(block)
        {
            if (_unstablePuzzleBlock.Contains(block.GridPos))
            {
                _unstablePuzzleBlock.Remove(block.GridPos);
                if (IsAllPuzzleBlockStable)
                    _onAllPuzzleBlockStable.RaiseEvent();
            }
            else
                Debug.LogWarning("Block " + block.GridPos.ToString() + " không tồn tại!!!");
        }
        else
            Debug.LogWarning("Không có Block được gửi vào OnAnyPuzzleBlockStable!!!");
    }

    private void HandleOnAnyPuzzleBlockUnstable(object value)
    {
        PuzzleBlockController block = value as PuzzleBlockController;
        if (block)
        {
            _unstablePuzzleBlock.Add(block.GridPos);
        }
        else
            Debug.LogWarning("Không có Block được gửi vào OnAnyPuzzleBlockUnstable!!!");
    }
}
