using UnityEngine.UIElements;

public class RotateBlock_Command : Command
{
    private PuzzleBlockController _puzzleBlock;
    private BlockRotateDirection _rotateDirection;
    public RotateBlock_Command(PuzzleBlockController puzzleBlock, BlockRotateDirection rotateDirection)
    {
        _puzzleBlock = puzzleBlock;
        _rotateDirection = rotateDirection;
    }



    public override bool TryExecute()
    {
        if (!_puzzleBlock.CanAction)
            return false;

        _puzzleBlock.RotateBlock(_rotateDirection);
        return true;

    }

    public override bool TryUndo()
    {
        if (!_puzzleBlock.CanAction)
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
        _puzzleBlock.RotateBlock(inverseRotateDirection);
        return true;
    }
}