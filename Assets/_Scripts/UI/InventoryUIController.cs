using System.Collections.Generic;
using UnityEngine;

public class InventoryUIController : MonoBehaviour
{
    [SerializeField] private PuzzleBlockManager _puzzleBlockManager;
    [SerializeField] private InventorySlotUIController _slotUIControllerPrefab;
    [SerializeField] private ObjectEventChannelSO _onAnyPuzzleBlockPlaced;
    [SerializeField] private ObjectEventChannelSO _onAnyPuzzleBlockRecalled;

    private List<InventorySlotUIController> _slots = new();

    private void Awake()
    {
        for (int i = 0; i < _puzzleBlockManager.Inventory.Count; i++)
        {
            var slot = GameObject.Instantiate(_slotUIControllerPrefab, this.transform);
            slot.gameObject.SetActive(true);
            _slots.Add(slot);
            slot.SetBlockID(i);
            slot.SetData(_puzzleBlockManager.Inventory[i].PuzzleBlockData);
            slot.SetQuantity(_puzzleBlockManager.Inventory[i].Quantity);
        }
    }

    private void OnEnable()
    {
        _onAnyPuzzleBlockPlaced.OnEventRaised += HandleOnAnyPuzzleBlockPlaced;
        _onAnyPuzzleBlockRecalled.OnEventRaised += HandleOnAnyPuzzleBlockRecalled;
    }

    private void OnDisable()
    {
        _onAnyPuzzleBlockPlaced.OnEventRaised -= HandleOnAnyPuzzleBlockPlaced;
        _onAnyPuzzleBlockRecalled.OnEventRaised -= HandleOnAnyPuzzleBlockRecalled;
    }

    private void HandleOnAnyPuzzleBlockPlaced(object block)
    {
        if(block is PuzzleBlockController)
        {
            UpdateInventoryUI();
        }
    }

    private void HandleOnAnyPuzzleBlockRecalled(object block)
    {
        if (block is PuzzleBlockController)
        {
            UpdateInventoryUI();
        }
    }

    private void UpdateInventoryUI()
    {
        for (int i = 0; i < _puzzleBlockManager.Inventory.Count; i++)
        {
            var slot = _slots[i];
            slot.SetData(_puzzleBlockManager.Inventory[i].PuzzleBlockData);
            slot.SetQuantity(_puzzleBlockManager.Inventory[i].Quantity);
        }
    }
}
