using UnityEngine;
using UnityEngine.InputSystem;

public class EditingBlock_PLayerState : IPlayerState
{
    public void Enter(PlayerContext ctx)
    {
        if (ctx.EditBlock != null)
        {
            Debug.Log("Đang tùy chỉnh Block: " + ctx.EditBlock);
            ctx.EditBlock.SetEditing(true);
        }
        else
        {
            Debug.Log("Chưa chọn block để tùy chỉnh!!!");
        }
    }

    public void Exit(PlayerContext ctx)
    {
        if (ctx.EditBlock != null)
        {
            Debug.Log("Kết thúc tùy chỉnh Block: " + ctx.EditBlock);
            ctx.EditBlock.SetEditing(false);
            ctx.RemoveEditBlock();
        }
        else
        {
            Debug.Log("Chưa có edit block!!!");
        }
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
            var block = PuzzleBlockController.RaycastPuzzleBlockControler(Mouse.current.position.ReadValue());
            if (block != null)
            {
                if (block != ctx.EditBlock)
                {
                    ctx.EditBlock.SetEditing(false);
                    ctx.SetEditBlock(block);
                    ctx.EditBlock.SetEditing(true);

                    ctx.StateMachine.ChangeState(ctx.StateMachine.EditingBlock_PLayerState);
                    return;
                }
            }
            else
            {
                ctx.StateMachine.ChangeState(ctx.StateMachine.Idle_PLayerState);
                return;
            }

        }

        if (Keyboard.current.wKey.wasReleasedThisFrame)
        {
            if(IsCameraFacingOXY(ctx.EditBlock.transform, ctx.MainCamera.transform, out bool isFront))
            {
                ctx.CommandHandleController.Execute(
                    new RotateBlock_Command(
                        ctx.PuzzleBlockManager,
                        ctx.EditBlock.GridPos,
                        isFront ? BlockRotateDirection.UpX : BlockRotateDirection.DownX));
            }
            else
            {
                ctx.CommandHandleController.Execute(
                    new RotateBlock_Command(
                        ctx.PuzzleBlockManager,
                        ctx.EditBlock.GridPos,
                        isFront ? BlockRotateDirection.UpZ : BlockRotateDirection.DownZ));
            }
            return;
        }

        if (Keyboard.current.sKey.wasReleasedThisFrame)
        {
            if (IsCameraFacingOXY(ctx.EditBlock.transform, ctx.MainCamera.transform, out bool isFront))
            {
                ctx.CommandHandleController.Execute(
                    new RotateBlock_Command(
                        ctx.PuzzleBlockManager,
                        ctx.EditBlock.GridPos,
                        isFront ? BlockRotateDirection.DownX : BlockRotateDirection.UpX));
            }
            else
            {
                ctx.CommandHandleController.Execute(
                    new RotateBlock_Command(
                        ctx.PuzzleBlockManager,
                        ctx.EditBlock.GridPos,
                        isFront ? BlockRotateDirection.DownZ : BlockRotateDirection.UpZ));
            }
            return;
        }

        if (Keyboard.current.aKey.wasReleasedThisFrame)
        {
            ctx.CommandHandleController.Execute(
                new RotateBlock_Command(
                    ctx.PuzzleBlockManager,
                        ctx.EditBlock.GridPos,
                    BlockRotateDirection.Left));
            return;
        }

        if (Keyboard.current.dKey.wasReleasedThisFrame)
        {
            ctx.CommandHandleController.Execute(
                new RotateBlock_Command(
                    ctx.PuzzleBlockManager,
                    ctx.EditBlock.GridPos,
                    BlockRotateDirection.Right));
            return;
        }

        if (Keyboard.current.backspaceKey.wasReleasedThisFrame)
        {
            ctx.CommandHandleController.Execute(
                new RecallBlock_Command(
                    ctx.PuzzleBlockManager,
                    ctx.EditBlock.GetData()));
            ctx.StateMachine.ChangeState(ctx.StateMachine.Idle_PLayerState);
            return;
        }

        if (Keyboard.current.escapeKey.wasReleasedThisFrame || ctx.EditBlock == null)
        {
            ctx.StateMachine.ChangeState(ctx.StateMachine.Idle_PLayerState);
            return;
        }
    }

    public bool IsCameraFacingOXY(Transform block, Transform camera, out bool isFront)
    {
        Vector3 direction = (camera.position - block.position).normalized;

        float dotOXY = Mathf.Abs(Vector3.Dot(direction, Vector3.forward));
        float dotOZY = Mathf.Abs(Vector3.Dot(direction, Vector3.right));

        bool isOXY = dotOXY >= dotOZY;

        isFront = isOXY
            ? Vector3.Dot(direction, Vector3.forward) > 0
            : Vector3.Dot(direction, Vector3.right) > 0;

        return isOXY;
    }
}