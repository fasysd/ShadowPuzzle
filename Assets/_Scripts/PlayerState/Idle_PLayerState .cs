using UnityEngine;
using UnityEngine.InputSystem;

public class Idle_PLayerState : IPlayerState
{
    public void Enter(PlayerContext ctx)
    {
        
    }

    public void Exit(PlayerContext ctx)
    {
        
    }

    public void HandleInput(PlayerContext ctx)
    {
        if (Mouse.current.middleButton.isPressed)
        {
            Vector2 deltaPosScreenPointer = Mouse.current.delta.ReadValue();
            ctx.MainCamera.RotateAroundTarget(deltaPosScreenPointer.normalized, 120 * Time.fixedDeltaTime);
        }

        if (Mouse.current.scroll.ReadValue().y != 0)
        {
            ctx.MainCamera.ScaleCamera( -Mouse.current.scroll.ReadValue().y * 160 * Time.fixedDeltaTime);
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
            var block = PuzzleBlockController.RaycastPuzzleBlockControler(Mouse.current.position.ReadValue());
            if (block != null)
            {
                ctx.SetEditBlock(block);
                ctx.StateMachine.ChangeState(ctx.StateMachine.EditingBlock_PLayerState);
                return;
            }
        }

        if (Keyboard.current.digit1Key.wasReleasedThisFrame)
        {
            ctx.SetPlaceBlock(0);
            Debug.Log(ctx.PlaceBlockID);
            ctx.StateMachine.ChangeState(ctx.StateMachine.PlacingBlock_PLayerState);
        }
        if (Keyboard.current.digit2Key.wasReleasedThisFrame)
        {
            ctx.SetPlaceBlock(1);
            Debug.Log(ctx.PlaceBlockID);
            ctx.StateMachine.ChangeState(ctx.StateMachine.PlacingBlock_PLayerState);
        }
        if (Keyboard.current.digit3Key.wasReleasedThisFrame)
        {
            ctx.SetPlaceBlock(2);
            Debug.Log(ctx.PlaceBlockID);
            ctx.StateMachine.ChangeState(ctx.StateMachine.PlacingBlock_PLayerState);
        }
        if (Keyboard.current.digit4Key.wasReleasedThisFrame)
        {
            ctx.SetPlaceBlock(3);
            Debug.Log(ctx.PlaceBlockID);
            ctx.StateMachine.ChangeState(ctx.StateMachine.PlacingBlock_PLayerState);
        }
        if (Keyboard.current.digit5Key.wasReleasedThisFrame)
        {
            ctx.SetPlaceBlock(4);
            Debug.Log(ctx.PlaceBlockID);
            ctx.StateMachine.ChangeState(ctx.StateMachine.PlacingBlock_PLayerState);
        }

        if (Keyboard.current.escapeKey.wasReleasedThisFrame)
        {
            Debug.Log("Thoát màn");
        }
    }
}