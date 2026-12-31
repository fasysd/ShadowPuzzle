using ShadowPuzzle;
using System.Collections;
using UnityEngine;

public enum BlockRotateDirection
{
    UpX,
    DownX,

    UpZ,
    DownZ,

    Left,
    Right,

    None
}

public struct PuzzleBlockData
{
    public int BlockID { get; }
    public Vector3Int GridPos { get; }
    public Quaternion Rotation { get; }

    public PuzzleBlockData(int blockID, Vector3Int gridPos, Quaternion rotation)
    {
        BlockID = blockID;
        GridPos = gridPos;
        Rotation = rotation;
    }
}

public class PuzzleBlockController : MonoBehaviour
{
    #region Static API
    public static PuzzleBlockController RaycastPuzzleBlockControler(Vector2 pointerScreenPosition)
    {
        Ray ray = Camera.main.ScreenPointToRay(pointerScreenPosition);

        if (Physics.Raycast(ray, out RaycastHit hit, 30, LayerMask.GetMask("PuzzleBlock", "GlowPuzzleBlock")))
        {
            PuzzleBlockController block = hit.collider.GetComponent<PuzzleBlockController>();

            return block;
        }
        return null;
    }
    #endregion

    [SerializeField] private int _blockID;
    [SerializeField, ReadOnly] private Vector3Int _gridPos;
    [SerializeField, ReadOnly] private PuzzleBlockManager _puzzleBlockManager;
    [SerializeField] private Outline _outline;
    [SerializeField] private ObjectEventChannelSO _onAnyPuzzleBlockChangeState;
    [SerializeField] private ObjectEventChannelSO _onAnyPuzzleBlockPlaced;
    [SerializeField] private ObjectEventChannelSO _onAnyPuzzleBlockRecalled;
    [SerializeField] private ObjectEventChannelSO _onAnyPuzzleBlockRotated;
    [SerializeField] private ObjectEventChannelSO _onAnyPuzzleBlockStable;
    [SerializeField] private ObjectEventChannelSO _onAnyPuzzleBlockUnstable;
    [SerializeField] private SelectiveBloomOverride _selectiveBloomOverride;

    [SerializeField] private bool _isPreviewBlock = false;

    public PuzzleBlockManager PuzzleBlockManager => _puzzleBlockManager;
    public bool IsStable => _isActing == false;
    public bool IsPreviewBlock => _isPreviewBlock;
    public int BlockID => _blockID;
    public Vector3Int GridPos => _gridPos;

    private bool _isInitialized;
    private bool _isActing;

    private void Awake()
    {
        _outline.enabled = false;
    }

    public void InitializePreviewBlock(int blockID, PuzzleBlockManager puzzleBlockManager)
    {
        if (_isInitialized)
            return;

        _isInitialized = true;
        _blockID = blockID;
        _puzzleBlockManager = puzzleBlockManager;
        _isPreviewBlock = true;
        this.GetComponent<Collider>().enabled = false;
        this.transform.localScale = Vector3.one;
    }

    public void Initialize(int blockID, PuzzleBlockManager puzzleBlockManager, Vector3Int gridPos)
    {
        if (_isInitialized)
            return;

        _isInitialized = true;
        _blockID = blockID;
        _puzzleBlockManager = puzzleBlockManager;
        _gridPos = gridPos;

        this.transform.position = new Vector3(gridPos.x, gridPos.y, gridPos.z) * _puzzleBlockManager.CellSize;
        this.transform.localScale = Vector3.zero;
    }

    public void SetEditing(bool enable)
    {
        _outline.enabled = enable;
    }

    public PuzzleBlockData GetData()
    {
        return new PuzzleBlockData(_blockID, _gridPos, transform.rotation);
    }

    public void PreviewBlock(Vector3Int gridPos)
    {
        if (!_isPreviewBlock)
            return;

        this._gridPos = gridPos;
        this.transform.position = new Vector3(gridPos.x, gridPos.y, gridPos.z) * _puzzleBlockManager.CellSize;
    }

    public void PlaceBlock()
    {
        if (_isActing)
            return;

        _onAnyPuzzleBlockPlaced.RaiseEvent(this);
        BlockSFXSourceController.Instance?.Play();
        StartCoroutine(PlayScaling(0, 1));
    }

    public void RecallBlock()
    {
        if (_isActing)
            return;

        this.GetComponent<Collider>().enabled = false;
        _onAnyPuzzleBlockRecalled.RaiseEvent(this);
        BlockSFXSourceController.Instance?.Play();
        StartCoroutine(PlayScaling(1, 0));
        Destroy(this.gameObject, 0.3f);
    }

    private IEnumerator PlayScaling(float from, float to)
    {
        _isActing = true;

        float elapsed = 0f;
        float rotateDuration = 0.25f;
        _onAnyPuzzleBlockUnstable.RaiseEvent(this);

        while (elapsed < rotateDuration)
        {
            elapsed += Time.deltaTime;

            float t = Mathf.Clamp01(elapsed / rotateDuration);

            transform.localScale = Vector3.one * Mathf.MoveTowards(from, to, t);
            _onAnyPuzzleBlockChangeState.RaiseEvent(this);

            yield return null;
        }

        _isActing = false;
        _onAnyPuzzleBlockStable.RaiseEvent(this);
    }

    public void RotateBlock(BlockRotateDirection direction)
    {
        if (_isActing)
            return;

        Vector3 axis;
        float angle;

        switch (direction)
        {
            case BlockRotateDirection.UpX:
                axis = Vector3.right;
                angle = -90f;
                break;

            case BlockRotateDirection.DownX:
                axis = Vector3.right;
                angle = 90f;
                break;

            case BlockRotateDirection.UpZ:
                axis = Vector3.forward;
                angle = 90f;
                break;

            case BlockRotateDirection.DownZ:
                axis = Vector3.forward;
                angle = -90f;
                break;

            case BlockRotateDirection.Left:
                axis = Vector3.up;
                angle = 90f;
                break;

            case BlockRotateDirection.Right:
                axis = Vector3.up;
                angle = -90f;
                break;

            default:
                return;
        }

        Quaternion deltaRotation = Quaternion.AngleAxis(angle, axis);

        Quaternion targetRotation = deltaRotation * this.transform.rotation;

        BlockSFXSourceController.Instance?.Play();
        StartCoroutine(PlayRotate(targetRotation));
        _onAnyPuzzleBlockRotated.RaiseEvent(this);
    }

    private IEnumerator PlayRotate(Quaternion to)
    {
        _isActing = true;
        _onAnyPuzzleBlockUnstable.RaiseEvent(this);

        Quaternion from = transform.rotation;
        float elapsed = 0f;
        float rotateDuration = 0.25f;

        while (elapsed < rotateDuration)
        {
            elapsed += Time.deltaTime;

            float t = Mathf.Clamp01(elapsed / rotateDuration);

            transform.rotation = Quaternion.Slerp(from, to, t);
            _onAnyPuzzleBlockChangeState.RaiseEvent(this);

            yield return null;
        }

        transform.rotation = to;

        _isActing = false;
        _onAnyPuzzleBlockStable.RaiseEvent(this);
    }

    public void StartSparkle(Color color)
    {
        this.gameObject.layer = LayerMask.NameToLayer("GlowPuzzleBlock");
        _selectiveBloomOverride.SetTintColor(color);
    }

    public void StopSparkle()
    {
        this.gameObject.layer = LayerMask.NameToLayer("PuzzleBlock");
    }
}
