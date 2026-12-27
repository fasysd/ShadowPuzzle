using UnityEngine;
using UnityEngine.InputSystem;

public class PlacingBlock_PLayerState : IPlayerState
{
    public void Enter(PlayerContext ctx)
    {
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

    public void Exit(PlayerContext ctx)
    {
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

    public void HandleInput(PlayerContext ctx)
    {
        var placeableBlock = PlaceableBlockHitBox.RaycastPlaceableBlockHitBox(Mouse.current.position.ReadValue());
        if (placeableBlock != null)
        {
            ctx.PuzzleBlockManager.PreviewBlock(ctx.PlaceBlockID, placeableBlock.GridPos);
        }
        else
        {
            ctx.PuzzleBlockManager.StopPreviewingBlock();
        }

        if (Mouse.current.middleButton.isPressed)
        {
            Vector2 deltaPosScreenPointer = Mouse.current.delta.ReadValue();
            ctx.MainCamera.RotateAroundTarget(deltaPosScreenPointer.normalized, 120 * Time.fixedDeltaTime);
        }

        if (Mouse.current.scroll.ReadValue().y != 0)
        {
            ctx.MainCamera.ScaleCamera(-Mouse.current.scroll.ReadValue().y * 160 * Time.fixedDeltaTime);
        }

        if (Keyboard.current.leftArrowKey.wasPressedThisFrame)
        {
            ctx.CommandHandleController.Undo();
            return;
        }

        if (Keyboard.current.rightArrowKey.wasPressedThisFrame)
        {
            ctx.CommandHandleController.Recall();
            return;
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

        //Chọn khối khác

        if (Keyboard.current.escapeKey.wasReleasedThisFrame)
        {
            Debug.Log("Thoát đặt Block, trở về Idle");
            ctx.StateMachine.ChangeState(ctx.StateMachine.Idle_PLayerState);
            return;
        }

        if(Keyboard.current.digit1Key.wasReleasedThisFrame)
        {
            ctx.SetPlaceBlock(0);
            Debug.Log(ctx.PlaceBlockID);
        }
        if (Keyboard.current.digit2Key.wasReleasedThisFrame)
        {
            ctx.SetPlaceBlock(1);
            Debug.Log(ctx.PlaceBlockID);
        }
        if (Keyboard.current.digit3Key.wasReleasedThisFrame)
        {
            ctx.SetPlaceBlock(2);
            Debug.Log(ctx.PlaceBlockID);
        }
        if (Keyboard.current.digit4Key.wasReleasedThisFrame)
        {
            ctx.SetPlaceBlock(3);
            Debug.Log(ctx.PlaceBlockID);
        }
        if (Keyboard.current.digit5Key.wasReleasedThisFrame)
        {
            ctx.SetPlaceBlock(4);
            Debug.Log(ctx.PlaceBlockID);
        }
    }
}