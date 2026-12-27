using System.Collections.Generic;
using UnityEngine;

public class GameController : MonoBehaviour
{
    [SerializeField] Vector3 _rootPosGird = Vector3.zero;
    [SerializeField] Vector3Int _gridSize = new Vector3Int(7, 7, 7);
    [SerializeField] float _cellSize = 1f;

    //Projecter Settings
    [SerializeField] private ObjectEventChannelSO _onAnyPuzzleBlockChangeState;
    [SerializeField] private List<ParallelTextureProjector> _projectorList = new();

    private float _lastTimeUpdateShadow = -5;

    private void OnEnable()
    {
        _onAnyPuzzleBlockChangeState.OnEventRaised += HandleOnAnyPuzzleBlockChangeState;
    }

    private void OnDisable()
    {
        _onAnyPuzzleBlockChangeState.OnEventRaised -= HandleOnAnyPuzzleBlockChangeState;
    }

    private void HandleOnAnyPuzzleBlockChangeState(object value)
    {
        if (Time.time - _lastTimeUpdateShadow < Time.deltaTime)
            return;

        _lastTimeUpdateShadow = Time.time;
        foreach (var item in _projectorList)
        {
            item.UpdateShadowMap();
        }
    }
}
