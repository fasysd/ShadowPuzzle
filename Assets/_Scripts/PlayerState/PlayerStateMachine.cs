using UnityEngine;
using UnityEngine.InputSystem;
using static Unity.Collections.AllocatorManager;

public abstract class PlayerState
{
    bool _hasInventorySlotClickedThisFrame;
    int _blockIdClicked;

    public virtual void Enter(PlayerContext ctx)
    {
        _hasInventorySlotClickedThisFrame = false;
        _blockIdClicked = -1;
        ctx.OnAnyInventorySlotClicked.OnEventRaised += HandleOnAnyInventorySlotClicked;
    }
    public virtual void HandleInput(PlayerContext ctx)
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

        if (_hasInventorySlotClickedThisFrame)
        {
            ctx.SetPlaceBlock(_blockIdClicked);
            ctx.StateMachine.ChangeState(ctx.StateMachine.PlacingBlock_PLayerState);
        }

        _hasInventorySlotClickedThisFrame = false;
    }
    public virtual void Exit(PlayerContext ctx)
    {
        ctx.OnAnyInventorySlotClicked.OnEventRaised -= HandleOnAnyInventorySlotClicked;
    }

    private void HandleOnAnyInventorySlotClicked(int blockID)
    {
        _hasInventorySlotClickedThisFrame = true;
        _blockIdClicked = blockID;
    }
}

public sealed class PlayerContext
{
    public PlayerStateMachine StateMachine { get; }
    public CameraController MainCamera { get; }
    public CommandHandleController CommandHandleController { get; }
    public PuzzleBlockManager PuzzleBlockManager { get; }
    public int PlaceBlockID { get; private set; }
    public PuzzleBlockController EditBlock { get; private set; }
    public IntEventChannelSO OnAnyInventorySlotClicked {  get; private set; }

    private IntEventChannelSO _onAnyPlaceBlockSelected;
    private ObjectEventChannelSO _onAnyEditingBlockSelected;

    public PlayerContext(PlayerStateMachine sm, CameraController camera, CommandHandleController commandHandleController, PuzzleBlockManager puzzleBlockManager,
        IntEventChannelSO onAnyPlaceBlockSelected, ObjectEventChannelSO onAnyEditingBlockSelected, IntEventChannelSO onAnyInventorySlotClicked)
    {
        StateMachine = sm;
        MainCamera = camera;
        CommandHandleController = commandHandleController;
        PuzzleBlockManager = puzzleBlockManager;

        _onAnyPlaceBlockSelected = onAnyPlaceBlockSelected;
        _onAnyEditingBlockSelected = onAnyEditingBlockSelected;
        OnAnyInventorySlotClicked = onAnyInventorySlotClicked;
    }

    public void SetPlaceBlock(int block)
    {
        if (block < 0 || block > this.PuzzleBlockManager.GetMaxPlaceBlockID())
            return;

        PlaceBlockID = block;
        _onAnyPlaceBlockSelected.RaiseEvent(PlaceBlockID);
    }

    public void RemovePlaceBlock()
    {
        PlaceBlockID = -1;
        _onAnyPlaceBlockSelected.RaiseEvent(PlaceBlockID);
    }

    public void SetEditBlock(PuzzleBlockController block)
    {
        EditBlock = block;
        _onAnyEditingBlockSelected.RaiseEvent(block);
    }

    public void RemoveEditBlock()
    {
        EditBlock = null;
        _onAnyEditingBlockSelected.RaiseEvent(null);
    }
}

public class PlayerStateMachine: MonoBehaviour
{
    [SerializeField, ReadOnly] private string _currentStateName;
    [SerializeField] private CameraController _cameraController;
    [SerializeField] private CommandHandleController _commandHandleController;
    [SerializeField] private PuzzleBlockManager _puzzleBlockManager;
    [SerializeField] private IntEventChannelSO _onAnyPlaceBlockSelected;
    [SerializeField] private ObjectEventChannelSO _onAnyEditingBlockSelected;
    [SerializeField] private IntEventChannelSO _onAnyInventorySlotClicked;

    public PlayerState CurrentState { get; private set; }

    private PlayerContext _playerContext;

    //State
    public Idle_PLayerState Idle_PLayerState { get; private set; }
    public PlacingBlock_PLayerState PlacingBlock_PLayerState { get; private set; }
    public EditingBlock_PLayerState EditingBlock_PLayerState{ get; private set; }

    private bool _lockHandleInput;

    private void Awake()
    {
        _playerContext = new PlayerContext(this, _cameraController, _commandHandleController, _puzzleBlockManager,
            _onAnyPlaceBlockSelected, _onAnyEditingBlockSelected, _onAnyInventorySlotClicked);

        this.Idle_PLayerState = new();
        this.PlacingBlock_PLayerState = new();
        this.EditingBlock_PLayerState = new();

        CurrentState = Idle_PLayerState;
        CurrentState.Enter(_playerContext);
        _currentStateName = CurrentState.GetType().Name;
    }

    public void ChangeState(PlayerState nextState)
    {
        if (nextState == null || nextState == CurrentState) return;
        CurrentState?.Exit(_playerContext);
        CurrentState = nextState;
        CurrentState.Enter(_playerContext);
        _currentStateName = nextState.GetType().Name;
    }

    public void LockHandleInput(bool lockHandleInput) => _lockHandleInput = lockHandleInput;

    private void Update()
    {
        if (CurrentState == null || _lockHandleInput)
            return;

        CurrentState.HandleInput(_playerContext);
    }
}