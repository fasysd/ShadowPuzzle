using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Events;

[Serializable]
public class Condition
{
    [SerializeField] private ProjectorController _projector;
    [SerializeField] private ProjectionDataExtractor _projectionDataExtractor;
    [SerializeField] private ProjectionMaskData _conditionMask;

    public ProjectionDataExtractor ProjectionDataExtractor => _projectionDataExtractor;
    public ProjectorController Projector => _projector;

    public bool CheckCondition()
    {
        return _conditionMask.IsAbsoluteMatched(_projectionDataExtractor.ExtractData(), 98);
    }
}

public class GameController : MonoBehaviour
{
    [SerializeField] private PlayerStateMachine _playerStateMachine;

    //Projecter Settings
    [SerializeField] private ObjectEventChannelSO _onAnyPuzzleBlockChangeState;
    [SerializeField] private List<ParallelTextureProjector> _projectorList = new();

    //Level Settings
    [SerializeField] private VoidEventChannelSO _onAllPuzzleBlockStable;
    [SerializeField] private List<Condition> conditions = new();
    [SerializeField] UnityEvent OnAllConditionFinish;

    private bool _shouldCheckCondition;
    private bool _shouldUpdateShadowMap;

    private void OnEnable()
    {
        _onAnyPuzzleBlockChangeState.OnEventRaised += HandleOnAnyPuzzleBlockChangeState;
        _onAllPuzzleBlockStable.OnEventRaised += HandleOnAllPuzzleBlockStable;

    }

    private void OnDisable()
    {
        _onAnyPuzzleBlockChangeState.OnEventRaised -= HandleOnAnyPuzzleBlockChangeState;
        _onAllPuzzleBlockStable.OnEventRaised -= HandleOnAllPuzzleBlockStable;
    }

    private void HandleOnAnyPuzzleBlockChangeState(object value)
    {
        if(!_shouldUpdateShadowMap)
            _shouldUpdateShadowMap = true;
    }

    [ContextMenu("Check Condition")]
    private void HandleOnAllPuzzleBlockStable()
    {
        if(!_shouldCheckCondition)
            _shouldCheckCondition = true;
    }

    private void LateUpdate()
    {
        if (_shouldUpdateShadowMap)
        {
            _shouldUpdateShadowMap = false;
            foreach (var item in _projectorList)
            {
                item.UpdateShadowMap();
            }
        }

        if (_shouldCheckCondition)
        {
            _shouldCheckCondition = false;
            _ = CheckCondition();
        }
    }

    private async Task CheckCondition()
    {
        _playerStateMachine.LockHandleInput(true);
        for (int i = 0; i < conditions.Count; i++)
        {
            conditions[i].ProjectionDataExtractor.CaptureData();
        }

        await Task.Delay(20);
        bool doWin = true;
        for (int i = 0; i < conditions.Count; i++)
        {
            if(!conditions[i].CheckCondition())
            {
                doWin = false;
                conditions[i].Projector.PlayIdleClip();
            }
            else
            {
                conditions[i].Projector.PlayWinClip();
            }
        }

        if(doWin)
        {
            OnAllConditionFinish?.Invoke();
        }

        _playerStateMachine.LockHandleInput(false);
    }
}
