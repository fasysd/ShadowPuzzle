using System.Collections.Generic;
using UnityEngine;

public class RecallBlock_Command : Command
{
    private PuzzleBlockManager _puzzleBlockManager;
    private PuzzleBlockData _puzzleBlockData;

    private List<PuzzleBlockData> _deletedBlockDataList;

    public RecallBlock_Command( PuzzleBlockManager puzzleBlockManager, PuzzleBlockData block)
    {
        _puzzleBlockManager = puzzleBlockManager;
        _puzzleBlockData = block;
    }

    public override bool TryExecute()
    {
        if (!_puzzleBlockManager.IsAllPuzzleBlockStable)
            return false;

        var block = _puzzleBlockManager.GetPuzzleBlock(_puzzleBlockData.GridPos);
        if(block.IsStable)
        {
            return _puzzleBlockManager.TryRecallPuzzleBlockWithGridPos(_puzzleBlockData.GridPos, out _deletedBlockDataList);
        }
        else
            return false;
    }
    public override bool TryUndo()
    {
        if (!_puzzleBlockManager.IsAllPuzzleBlockStable)
            return false;

        foreach (var item in _deletedBlockDataList)
        {
            _puzzleBlockManager.PlaceBlockWithBlockData(item);
        }

        return true;
    }
}