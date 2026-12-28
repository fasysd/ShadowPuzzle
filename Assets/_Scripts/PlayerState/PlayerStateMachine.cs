using UnityEngine;
using UnityEngine.InputSystem;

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

    public PlayerContext(PlayerStateMachine sm, CameraController camera, CommandHandleController commandHandleController, PuzzleBlockManager puzzleBlockManager)
    {
        StateMachine = sm;
        MainCamera = camera;
        CommandHandleController = commandHandleController;
        PuzzleBlockManager = puzzleBlockManager;
    }

    public void SetPlaceBlock(int block)
    {
        PlaceBlockID = block;
    }

    public void RemovePlaceBlock()
    {
        PlaceBlockID = -1;
    }

    public void SetEditBlock(PuzzleBlockController block)
    {
        EditBlock = block;
    }

    public void RemoveEditBlock()
    {
        EditBlock = null;
    }
}

public class PlayerStateMachine: MonoBehaviour
{
    [SerializeField, ReadOnly] private string _currentStateName;
    [SerializeField] private CameraController _cameraController;
    [SerializeField] private CommandHandleController _commandHandleController;
    [SerializeField] private PuzzleBlockManager _puzzleBlockManager;

    public IPlayerState CurrentState { get; private set; }

    private PlayerContext _playerContext;

    //State
    public Idle_PLayerState Idle_PLayerState { get; private set; }
    public PlacingBlock_PLayerState PlacingBlock_PLayerState { get; private set; }
    public EditingBlock_PLayerState EditingBlock_PLayerState{ get; private set; }

    private bool _lockHandleInput;

    private void Awake()
    {
        _playerContext = new PlayerContext(this, _cameraController, _commandHandleController, _puzzleBlockManager);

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