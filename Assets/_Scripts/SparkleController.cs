using UnityEngine;
using static UnityEditor.Progress;

public enum SparkleType
{
    Star,
    Moon,
    Lantern
}
public class SparkleController : MonoBehaviour
{
    [SerializeField] private SparkleType _sparkleType;
    [SerializeField, ReadOnly] private Vector3Int _gridPos;
    [SerializeField] private ObjectEventChannelSO _onAnyPuzzleBlockPlaced;
    [SerializeField] private ObjectEventChannelSO _onAnyPuzzleBlockRecalled;
    [SerializeField] private Animator _animator;
    [SerializeField] private Transform _object;
    [SerializeField] private ObjectEventChannelSO _onAnySparkleColleted;
    [SerializeField] private ObjectEventChannelSO _onAnySparkleUncollected;
    [ColorUsage(false, true)]
    public Color _tintColor = Color.white;

    public SparkleType Type => _sparkleType;

    private void Awake()
    {
        var pos = this.transform.position;
        _gridPos = new Vector3Int(Mathf.RoundToInt(pos.x), Mathf.RoundToInt(pos.y), Mathf.RoundToInt(pos.z));
        this.transform.position = new Vector3(_gridPos.x, _gridPos.y, _gridPos.z) * 1;
    }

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
            SparkleSFXSourceController.Instance.Play();
            _onAnySparkleColleted.RaiseEvent(this);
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
            _onAnySparkleUncollected.RaiseEvent(this);
        }
    }
}
