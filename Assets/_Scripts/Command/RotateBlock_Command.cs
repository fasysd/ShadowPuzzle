using UnityEngine;
using UnityEngine.UIElements;

public class RotateBlock_Command : Command
{
    private PuzzleBlockManager _puzzleBlockManager;
    private Vector3Int _puzzleBlockGridPos;
    private BlockRotateDirection _rotateDirection;
    public RotateBlock_Command(PuzzleBlockManager puzzleBlockManager, Vector3Int puzzleBlockGridPos, BlockRotateDirection rotateDirection)
    {
        _puzzleBlockManager = puzzleBlockManager;
        _puzzleBlockGridPos = puzzleBlockGridPos;
        _rotateDirection = rotateDirection;
    }



    public override bool TryExecute()
    {
        var block = _puzzleBlockManager.GetPuzzleBlockWithGridPos(_puzzleBlockGridPos);
        if (!block.CanAction)
            return false;

        block.RotateBlock(_rotateDirection);
        return true;

    }

    public override bool TryUndo()
    {
        var block = _puzzleBlockManager.GetPuzzleBlockWithGridPos(_puzzleBlockGridPos);
        if (!block.CanAction)
            return false;

        BlockRotateDirection inverseRotateDirection;
        switch (_rotateDirection)
        {
            case BlockRotateDirection.UpX:
                inverseRotateDirection = BlockRotateDirection.DownX;
                break;

            case BlockRotateDirection.DownX:
                inverseRotateDirection = BlockRotateDirection.UpX;
                break;

            case BlockRotateDirection.UpZ:
                inverseRotateDirection = BlockRotateDirection.DownZ;
                break;

            case BlockRotateDirection.DownZ:
                inverseRotateDirection = BlockRotateDirection.UpZ;
                break;

            case BlockRotateDirection.Left:
                inverseRotateDirection = BlockRotateDirection.Right;
                break;

            case BlockRotateDirection.Right:
                inverseRotateDirection = BlockRotateDirection.Left;
                break;

            default:
                inverseRotateDirection = BlockRotateDirection.None;
                break;
        }
        block.RotateBlock(inverseRotateDirection);
        return true;
    }
}