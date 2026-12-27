using UnityEngine;

public class SparkleController : MonoBehaviour
{
    [SerializeField] private Vector3Int _gridPos;
    [SerializeField] private ObjectEventChannelSO _onAnyPuzzleBlockPlaced;
    [SerializeField] private ObjectEventChannelSO _onAnyPuzzleBlockRecalled;
    [SerializeField] private Animator _animator;
    [SerializeField] private Transform _object;
    [ColorUsage(false, true)]
    public Color _tintColor = Color.white;

    private void OnEnable()
    {
        _onAnyPuzzleBlockPlaced.OnEventRaised += HandleOnAnyPuzzleBlockPlaced;
        _onAnyPuzzleBlockRecalled.OnEventRaised += HandleOnAnyPuzzleBlockRecall;
    }

    private void OnDisable()
    {
        _onAnyPuzzleBlockPlaced.OnEventRaised -= HandleOnAnyPuzzleBlockPlaced;
        _onAnyPuzzleBlockRecalled.OnEventRaised -= HandleOnAnyPuzzleBlockRecall;
    }

    private void HandleOnAnyPuzzleBlockPlaced(object other)
    {
        var block = other as PuzzleBlockController;
        if (block != null && !block.IsPreviewBlock && block.GridPos == this._gridPos)
        {
            block.StartSparkle(_tintColor);
            _animator.enabled = false;
            _object.gameObject.SetActive(false);
        }
    }

    private void HandleOnAnyPuzzleBlockRecall(object other)
    {
        var block = other as PuzzleBlockController;
        if (block != null && !block.IsPreviewBlock && block.GridPos == this._gridPos)
        {
            block.StopSparkle();
            _animator.enabled = true;
            _object.gameObject.SetActive(true);
        }
    }
}
