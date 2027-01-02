using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Events;

[Serializable]
public class Condition
{
    [SerializeField] private ProjectionDataExtractor _projectionDataExtractor;
    [SerializeField] private ProjectionMaskData _conditionMask;
    [SerializeField] private UnityEvent _onFinishCondition;
    [SerializeField] private UnityEvent _onUnfinishCondition;

    public ProjectionDataExtractor ProjectionDataExtractor => _projectionDataExtractor;

    public bool CheckCondition()
    {
        if(_conditionMask.IsAbsoluteMatched(_projectionDataExtractor.ExtractData(), 98))
        {
            _onFinishCondition?.Invoke();
            return true;
        }
        _onUnfinishCondition?.Invoke();
        return false;
    }
}

public class GameController : MonoBehaviour
{
    [SerializeField, Range(1, 10)] private int _levelID = 1;
    [SerializeField] private PlayerStateMachine _playerStateMachine;

    //Projecter Settings
    [SerializeField] private ObjectEventChannelSO _onAnyPuzzleBlockChangeState;
    [SerializeField] private List<ParallelTextureProjector> _projectorList = new();

    //Level Settings
    [SerializeField] private ObjectEventChannelSO _onAnySparkleCollected;
    [SerializeField] private ObjectEventChannelSO _onAnySparkleUnCollected;
    [SerializeField] private VoidEventChannelSO _onAllPuzzleBlockStable;
    [SerializeField] private List<Condition> conditions = new();
    [SerializeField] UnityEvent OnAllConditionFinish;

    private bool _shouldCheckCondition;
    private bool _shouldUpdateShadowMap;
    private bool _lanternCollected;
    private bool _moonCollected;
    private bool _starCollected;

    private void OnEnable()
    {
        _onAnyPuzzleBlockChangeState.OnEventRaised += HandleOnAnyPuzzleBlockChangeState;
        _onAllPuzzleBlockStable.OnEventRaised += HandleOnAllPuzzleBlockStable;
        _onAnySparkleCollected.OnEventRaised += HandleOnAnySparkleCollected;
        _onAnySparkleUnCollected.OnEventRaised += HandleOnAnySparkleUnCollected;

    }

    private void OnDisable()
    {
        _onAnyPuzzleBlockChangeState.OnEventRaised -= HandleOnAnyPuzzleBlockChangeState;
        _onAllPuzzleBlockStable.OnEventRaised -= HandleOnAllPuzzleBlockStable;
        _onAnySparkleCollected.OnEventRaised -= HandleOnAnySparkleCollected;
        _onAnySparkleUnCollected.OnEventRaised -= HandleOnAnySparkleUnCollected;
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
            conditions[i].ProjectionDataExtractor.projector.UpdateShadowMap();
            await conditions[i].ProjectionDataExtractor.CaptureDataAsync();
        }

        bool doWin = true;
        for (int i = 0; i < conditions.Count; i++)
        {
            if(!conditions[i].CheckCondition())
            {
                doWin = false;
            }
        }

        if(doWin)
        {
            OnAllConditionFinish?.Invoke();
            SaveData();
        }

        _playerStateMachine.LockHandleInput(false);
    }

    private void HandleOnAnySparkleCollected(object value)
    {
        SparkleController sparkle = value as SparkleController;
        if (sparkle)
        {
            switch (sparkle.Type)
            {
                case SparkleType.Lantern:
                    _lanternCollected = true; break;
                case SparkleType.Moon:
                    _moonCollected = true; break;
                case SparkleType.Star:
                    _starCollected = true; break;
            }
        }
    }

    private void HandleOnAnySparkleUnCollected(object value)
    {
        SparkleController sparkle = value as SparkleController;
        if (sparkle)
        {
            switch (sparkle.Type)
            {
                case SparkleType.Lantern:
                    _lanternCollected = false; break;
                case SparkleType.Moon:
                    _moonCollected = false; break;
                case SparkleType.Star:
                    _starCollected = false; break;
            }
        }
    }

    private void SaveData()
    {
        LevelSaveData saveLevelData = SaveManager.GetLevel(_levelID);
        LevelSaveData currentLevelData = new LevelSaveData()
        {
            levelID = _levelID,
            finished = true,
            lanternCollected = _lanternCollected,
            moonCollected = _moonCollected,
            starCollected = _starCollected,
        };
        if (saveLevelData != null)
        {
            int maxSaveSparkle = (saveLevelData.lanternCollected ? 1 : 0) + (saveLevelData.moonCollected ? 1 : 0) + (saveLevelData.starCollected ? 1 : 0);
            int currentSparkle = (currentLevelData.lanternCollected ? 1 : 0) + (currentLevelData.moonCollected ? 1 : 0) + (currentLevelData.starCollected ? 1 : 0);
            
            //Nếu thu thập Dấu sáng nhiều hơn lần được lưu thì sẽ ghi đè.
            if(currentSparkle > maxSaveSparkle)
            {
                SaveManager.SetLevel(currentLevelData);
            }
        }
        else
        {
            SaveManager.SetLevel(currentLevelData);
        }

        //Mở khóa cấp mới
        LevelSaveData nextLevelData = SaveManager.GetLevel(_levelID + 1);
        if(nextLevelData == null)
        {
            nextLevelData = new LevelSaveData()
            {
                levelID = _levelID + 1,
            };
            SaveManager.SetLevel(nextLevelData);
        }

    }
}
