using UnityEngine;
using UnityEngine.InputSystem;

public class PlacingBlock_PLayerState : PlayerState
{
    bool _hasInventorySlotClickedThisFrame;
    int _blockIdClicked;

    public override void Enter(PlayerContext ctx)
    {
        base.Enter(ctx);
        if (ctx.PlaceBlockID != -1)
        {
            Debug.Log("Đang đặt Block: " + ctx.PlaceBlockID);
        }
        else
        {
            Debug.Log("Chưa chọn block để đặt!!!");
        }
        ctx.PuzzleBlockManager.ShowPlaceableHitbox();
    }

    public override void Exit(PlayerContext ctx)
    {
        base.Exit(ctx);
        if (ctx.PlaceBlockID != -1)
        {
            Debug.Log("Kết thúc đặt Block: " + ctx.PlaceBlockID);
            ctx.PuzzleBlockManager.StopPreviewingBlock();
            ctx.RemovePlaceBlock();
        }
        else
        {
            Debug.Log("Chưa có place block!!!");
        }
        ctx.PuzzleBlockManager.HidePlaceableHitbox();
    }

    public override void HandleInput(PlayerContext ctx)
    {
        base.HandleInput(ctx);

        var placeableBlock = PlaceableBlockHitBox.RaycastPlaceableBlockHitBox(Mouse.current.position.ReadValue());
        if (placeableBlock != null)
        {
            ctx.PuzzleBlockManager.PreviewBlock(ctx.PlaceBlockID, placeableBlock.GridPos);
        }
        else
        {
            ctx.PuzzleBlockManager.StopPreviewingBlock();
        }

        if (Mouse.current.leftButton.wasReleasedThisFrame)
        {
            if (placeableBlock != null)
            {
                ctx.CommandHandleController.Execute(new PlaceBlock_Command(ctx.PuzzleBlockManager, placeableBlock.GridPos, ctx.PlaceBlockID));
                ctx.StateMachine.ChangeState(ctx.StateMachine.Idle_PLayerState);
                return;
            }
        }

        if (Keyboard.current.escapeKey.wasReleasedThisFrame)
        {
            Debug.Log("Thoát đặt Block, trở về Idle");
            ctx.StateMachine.ChangeState(ctx.StateMachine.Idle_PLayerState);
            return;
        }
    }
}