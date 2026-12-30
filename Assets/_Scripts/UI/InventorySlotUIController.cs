using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class InventorySlotUIController : MonoBehaviour
{
    [SerializeField, ReadOnly] int _blockID = -1;
    [SerializeField, ReadOnly] PuzzleBlockDataSO _dataSO;
    [SerializeField, ReadOnly] int _quantity;

    [SerializeField] Image _icon;
    [SerializeField] TextMeshProUGUI _quantityText;

    [SerializeField] IntEventChannelSO _onAnyInventorySlotClicked;

    public void SetBlockID(int blockID)
    {
        _blockID = blockID;
    }
    public void SetData(PuzzleBlockDataSO dataSO)
    {
        _dataSO = dataSO;
        _icon.sprite = _dataSO.DisplayImage;
    }
    public void SetQuantity(int quantity)
    {
        _quantity = quantity;
        _quantityText.text = _quantity.ToString();
    }

    public void SelectBlockID()
    {
        _onAnyInventorySlotClicked.RaiseEvent(_blockID);
    }
}
