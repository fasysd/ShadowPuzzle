using UnityEngine;

public class PlaceBlock_Command: Command
{
    private PuzzleBlockManager _puzzleBlockManager;
    private Vector3Int _gridPos;
    private int _blockID;

    public PlaceBlock_Command(PuzzleBlockManager puzzleBlockManager, Vector3Int sourceBlockGridPos, int blockID) 
    {
        _puzzleBlockManager = puzzleBlockManager;
        _gridPos = sourceBlockGridPos;
        _blockID = blockID;
    }

    public override bool TryExecute()
    {
        if (!_puzzleBlockManager.IsAllPuzzleBlockStable)
            return false;

        var placeBlock = _puzzleBlockManager.PlaceBlockWithGridPos(_blockID, _gridPos);

        if (placeBlock != null)
        {
            return true;
        }
        else
        {
            return false;
        }
    }
    public override bool TryUndo()
    {
        if (!_puzzleBlockManager.IsAllPuzzleBlockStable)
            return false;

        var block = _puzzleBlockManager.GetPuzzleBlock(_gridPos);
        if (block != null && block.IsStable)
            return _puzzleBlockManager.TryRecallPuzzleBlockWithGridPos(_gridPos);
        else
            return false;
    }
}