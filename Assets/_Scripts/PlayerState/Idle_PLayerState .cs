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
            var block = PuzzleBlockController.RaycastFacePuzzleBlockControler(Mouse.current.position.ReadValue(), out BlockFace face);
            if (block != null)
            {
                ctx.SetEditBlock(block);
                Debug.Log("Tùy chỉnh Block " + ctx.EditBlock.name + "/" + face);
                ctx.StateMachine.ChangeState(ctx.StateMachine.EditingBlock_PLayerState);
                return;
            }
            else
            {
                //ctx.SetPlaceBlock(new PuzzleBlockController());
                //Debug.Log("Chọn đặt Block " + ctx.PlaceBlock + " để đặt!!!");
                //ctx.StateMachine.ChangeState(ctx.StateMachine.PlacingBlock_PLayerState);
                //return;
            }
        }

        if (Keyboard.current.escapeKey.wasReleasedThisFrame)
        {
            Debug.Log("Thoát màn");
        }
    }

    public void Tick(PlayerContext ctx)
    {
    }
}