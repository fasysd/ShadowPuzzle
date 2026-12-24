using System.Collections.Generic;
using UnityEngine;

public class GameController : MonoBehaviour
{
    [SerializeField] Vector3 _rootPosGird = Vector3.zero;
    [SerializeField] Vector3Int _gridSize = new Vector3Int(7, 7, 7);
    [SerializeField] float _cellSize = 1f;

    //Projecter Settings
    [SerializeField] private VoidEventChannelSO _onAnyPuzzleBlockChangeState;
    [SerializeField] private List<ParallelTextureProjector> _projectorList = new();

    private void OnEnable()
    {
        _onAnyPuzzleBlockChangeState.OnEventRaised += HandleOnAnyPuzzleBlockChangeState;
    }

    private void OnDisable()
    {
        _onAnyPuzzleBlockChangeState.OnEventRaised -= HandleOnAnyPuzzleBlockChangeState;
    }

    private void HandleOnAnyPuzzleBlockChangeState()
    {
        foreach (var item in _projectorList)
        {
            item.UpdateShadowMap();
        }
    }
}
