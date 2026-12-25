using UnityEngine;

public class PlaceBlock_Command: Command
{
    private PuzzleBlockManager _puzzleBlockManager;
    private Vector3Int _sourceBlockGridPos;
    private BlockFace _sourceWorldFace;
    private int _blockID;

    private Vector3Int _placeBlockGridPos;

    public PlaceBlock_Command(PuzzleBlockManager puzzleBlockManager, Vector3Int sourceBlockGridPos, BlockFace sourceLocalFace, int blockID) 
    {
        _puzzleBlockManager = puzzleBlockManager;
        _sourceBlockGridPos = sourceBlockGridPos;
        _sourceWorldFace = sourceLocalFace;
        _blockID = blockID;
    }

    public override bool TryExecute()
    {
        var placeBlock = _puzzleBlockManager.PlaceBlockWithSourceBlockAndFace(
            _blockID,
            _sourceBlockGridPos,
            _sourceWorldFace);

        if (placeBlock != null)
        {
            _placeBlockGridPos = placeBlock.GridPos;
            return true;
        }
        else
        {
            return false;
        }
    }
    public override bool TryUndo()
    {
        if (_puzzleBlockManager.GetPuzzleBlockWithGridPos(_placeBlockGridPos).IsStable)
            return _puzzleBlockManager.TryRecallPuzzleBlockWithGridPos(_placeBlockGridPos);
        else
            return false;
    }
}