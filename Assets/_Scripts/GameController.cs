using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

[Serializable]
public class WinConditionChecker
{
    [SerializeField] private ProjectionDataExtractor _projectionDataExtractor;
    [SerializeField] private ProjectionMaskData _conditionMask;

    public ProjectionDataExtractor ProjectionDataExtractor => _projectionDataExtractor;

    public bool CheckCondition()
    {
        return _conditionMask.IsAbsoluteMatched(_projectionDataExtractor.ExtractData(), 95);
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
    [SerializeField] private List<WinConditionChecker> conditions = new();

    private bool _shouldCheckCondition, _shouldCheckCondition2;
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
                break;
            }
        }
        for (int i = 0; i < conditions.Count; i++)
        {
            Debug.Log("Điều kiện " + i + " :" + conditions[i].CheckCondition());
        }
        if(doWin) 
            _playerStateMachine.LockHandleInput(true);
        else
            _playerStateMachine.LockHandleInput(false);
    }
}
