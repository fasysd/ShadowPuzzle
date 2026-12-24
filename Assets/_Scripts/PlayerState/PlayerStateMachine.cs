using UnityEngine;
using UnityEngine.InputSystem;

public interface IPlayerState
{
    void Enter(PlayerContext ctx);
    void HandleInput(PlayerContext ctx);
    void Tick(PlayerContext ctx);
    void Exit(PlayerContext ctx);
}

public sealed class PlayerContext
{
    public PlayerStateMachine StateMachine { get; }
    public CameraController MainCamera { get; }
    public CommandHandleController CommandHandleController { get; }
    public PuzzleBlockController PlaceBlock { get; private set; }
    public PuzzleBlockController EditBlock { get; private set; }

    public PlayerContext(PlayerStateMachine sm, CameraController camera, CommandHandleController commandHandleController)
    {
        StateMachine = sm;
        MainCamera = camera;
        CommandHandleController = commandHandleController;
    }

    public void SetPlaceBlock(PuzzleBlockController block)
    {
        PlaceBlock = block;
    }

    public void RemovePlaceBlock()
    {
        PlaceBlock = null;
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

    public IPlayerState CurrentState { get; private set; }

    private PlayerContext _playerContext;

    //State
    public Idle_PLayerState Idle_PLayerState { get; private set; }
    public PlacingBlock_PLayerState PlacingBlock_PLayerState { get; private set; }
    public EditingBlock_PLayerState EditingBlock_PLayerState{ get; private set; }


    private void Awake()
    {
        _playerContext = new PlayerContext(this, _cameraController, _commandHandleController);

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

    private void Update()
    {
        if (CurrentState == null)
            return;

        CurrentState.HandleInput(_playerContext);
        CurrentState.Tick(_playerContext);
    }
}