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
        if (!_puzzleBlockManager.IsAllPuzzleBlockStable)
            return false;

        var block = _puzzleBlockManager.GetPuzzleBlock(_puzzleBlockGridPos);
        if (!block.IsStable)
            return false;

        block.RotateBlock(_rotateDirection);
        return true;

    }

    public override bool TryUndo()
    {
        if (!_puzzleBlockManager.IsAllPuzzleBlockStable)
            return false;

        var block = _puzzleBlockManager.GetPuzzleBlock(_puzzleBlockGridPos);
        if (block == null || !block.IsStable)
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