using UnityEngine;

public class RecallBlock_Command : Command
{
    private PuzzleBlockManager _puzzleBlockManager;
    private Vector3Int _gridPos;

    private int _idBlock;
    private Quaternion _rotation;

    public RecallBlock_Command( PuzzleBlockManager puzzleBlockManager, Vector3Int gridPos)
    {
        _puzzleBlockManager = puzzleBlockManager;
        _gridPos = gridPos;
        _idBlock = _puzzleBlockManager.GetPuzzleBlockWithGridPos(_gridPos).BlockID;
        _rotation = _puzzleBlockManager.GetPuzzleBlockWithGridPos(_gridPos).transform.rotation;
    }

    public override bool TryExecute()
    {
        var block = _puzzleBlockManager.GetPuzzleBlockWithGridPos(_gridPos);
        if(block.CanAction)
        {
            return _puzzleBlockManager.TryRecallPuzzleBlockWithGridPos(_gridPos);
        }
        else
            return false;
    }
    public override bool TryUndo()
    {
        var result = _puzzleBlockManager.PlaceBlockWithGridPos(_idBlock, _gridPos);
        if (result)
        {
            var block = _puzzleBlockManager.GetPuzzleBlockWithGridPos(_gridPos);
            block.transform.rotation = _rotation;
        }
        return result;
    }
}