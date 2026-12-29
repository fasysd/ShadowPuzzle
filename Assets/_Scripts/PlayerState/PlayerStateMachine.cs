using UnityEngine;
using UnityEngine.InputSystem;
using static Unity.Collections.AllocatorManager;

public interface IPlayerState
{
    void Enter(PlayerContext ctx);
    void HandleInput(PlayerContext ctx);
    void Exit(PlayerContext ctx);
}

public sealed class PlayerContext
{
    public PlayerStateMachine StateMachine { get; }
    public CameraController MainCamera { get; }
    public CommandHandleController CommandHandleController { get; }
    public PuzzleBlockManager PuzzleBlockManager { get; }
    public int PlaceBlockID { get; private set; }
    public PuzzleBlockController EditBlock { get; private set; }

    private IntEventChannelSO _onAnyPlaceBlockSelected;
    private ObjectEventChannelSO _onAnyEditingBlockSelected;

    public PlayerContext(PlayerStateMachine sm, CameraController camera, CommandHandleController commandHandleController, PuzzleBlockManager puzzleBlockManager,
        IntEventChannelSO onAnyPlaceBlockSelected, ObjectEventChannelSO onAnyEditingBlockSelected)
    {
        StateMachine = sm;
        MainCamera = camera;
        CommandHandleController = commandHandleController;
        PuzzleBlockManager = puzzleBlockManager;

        _onAnyPlaceBlockSelected = onAnyPlaceBlockSelected;
        _onAnyEditingBlockSelected = onAnyEditingBlockSelected;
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

    public IPlayerState CurrentState { get; private set; }

    private PlayerContext _playerContext;

    //State
    public Idle_PLayerState Idle_PLayerState { get; private set; }
    public PlacingBlock_PLayerState PlacingBlock_PLayerState { get; private set; }
    public EditingBlock_PLayerState EditingBlock_PLayerState{ get; private set; }

    private bool _lockHandleInput;

    private void Awake()
    {
        _playerContext = new PlayerContext(this, _cameraController, _commandHandleController, _puzzleBlockManager,
            _onAnyPlaceBlockSelected, _onAnyEditingBlockSelected);

        this.Idle_PLayerState = new();
        this.PlacingBlock_PLayerState = new();
        this.EditingBlock_PLayerState = new();

        CurrentState = Idle_PLayerState;
        CurrentState.Enter(_playerContext);
        _currentStateName = CurrentState.GetType().Name;
    }

    public void ChangeState(IPlayerState nextState)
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