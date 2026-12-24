using UnityEngine;
using UnityEngine.InputSystem;

public class PlacingBlock_PLayerState : IPlayerState
{
    public void Enter(PlayerContext ctx)
    {
        if (ctx.PlaceBlock != null)
        {
            Debug.Log("Đang đặt Block: " + ctx.PlaceBlock);
        }
        else
        {
            Debug.Log("Chưa chọn block để đặt!!!");
        }
    }

    public void Exit(PlayerContext ctx)
    {
        if (ctx.PlaceBlock != null)
        {
            Debug.Log("Kết thúc đặt Block: " + ctx.PlaceBlock);
            ctx.RemovePlaceBlock();
        }
        else
        {
            Debug.Log("Chưa có place block!!!");
        }
    }

    public void HandleInput(PlayerContext ctx)
    {
        if (Mouse.current.middleButton.isPressed)
        {
            Vector2 deltaPosScreenPointer = Mouse.current.delta.ReadValue();
            ctx.MainCamera.RotateAroundTarget(deltaPosScreenPointer.normalized, 120 * Time.fixedDeltaTime);
            return;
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
            var block = ctx.PlaceBlock;
            ctx.SetEditBlock(block);
            Debug.Log("Đã đặt Block: " + ctx.EditBlock.name);
            ctx.StateMachine.ChangeState(ctx.StateMachine.EditingBlock_PLayerState);
            return;
        }

        //Chọn khối khác

        if (Keyboard.current.escapeKey.wasReleasedThisFrame)
        {
            Debug.Log("Thoát đặt Block, trở về Idle");
            ctx.StateMachine.ChangeState(ctx.StateMachine.Idle_PLayerState);
            return;
        }
    }

    public void Tick(PlayerContext ctx)
    {
    }
}