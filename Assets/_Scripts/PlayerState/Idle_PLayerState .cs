using UnityEngine;
using UnityEngine.InputSystem;

public class Idle_PLayerState : PlayerState
{
    public override void Enter(PlayerContext ctx)
    {
        base.Enter(ctx);
    }

    public override void Exit(PlayerContext ctx)
    {
        base.Exit(ctx);
    }

    public override void HandleInput(PlayerContext ctx)
    {
        base.HandleInput(ctx);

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

        if (Keyboard.current.escapeKey.wasReleasedThisFrame)
        {
            Debug.Log("Thoát màn");
        }
    }
}