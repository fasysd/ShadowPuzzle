using System.Collections;
using UnityEngine;

public enum BlockFace
{
    Top,
    Bottom,
    Left,
    Right,
    Front,
    Back,
    None
}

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

        if (Physics.Raycast(ray, out RaycastHit hit))
        {
            PuzzleBlockController block = hit.collider.GetComponent<PuzzleBlockController>();

            return block;
        }
        return null;
    }

    public static PuzzleBlockController RaycastFacePuzzleBlockControler(Vector2 pointerScreenPosition, out BlockFace localFace)
    {
        Ray ray = Camera.main.ScreenPointToRay(pointerScreenPosition);

        if (Physics.Raycast(ray, out RaycastHit hit))
        {
            PuzzleBlockController block = hit.collider.GetComponent<PuzzleBlockController>();
            if(block != null) localFace = block.GetHitLocalFace(hit);
            else localFace = BlockFace.None;

            return block;
        }

        localFace = BlockFace.None;
        return null;
    }

    /// <summary>
    /// Lấy Vector tương ứng với một Face.
    /// </summary>
    public static Vector3 GetFaceDirection(BlockFace face)
    {
        return face switch
        {
            BlockFace.Top => Vector3.up,
            BlockFace.Bottom => Vector3.down,

            BlockFace.Left => Vector3.left,
            BlockFace.Right => Vector3.right,

            BlockFace.Front => Vector3.forward,
            BlockFace.Back => Vector3.back,

            _ => Vector3.zero
        };
    }

    public static Vector3Int GetFaceDirectionInt(BlockFace face)
    {
        return face switch
        {
            BlockFace.Top => Vector3Int.up,
            BlockFace.Bottom => Vector3Int.down,

            BlockFace.Left => Vector3Int.left,
            BlockFace.Right => Vector3Int.right,

            BlockFace.Front => Vector3Int.forward,
            BlockFace.Back => Vector3Int.back,

            _ => Vector3Int.zero
        };
    }

    /// <summary>
    /// Chuyển Vector thành Face gần nhất.
    /// </summary>
    public static BlockFace GetFaceFromDirection(Vector3 direction)
    {
        if (direction.sqrMagnitude < 0.0001f)
            return BlockFace.None;

        direction.Normalize();

        Vector3 absDirection = new Vector3(
            Mathf.Abs(direction.x),
            Mathf.Abs(direction.y),
            Mathf.Abs(direction.z)
        );

        if (absDirection.x >= absDirection.y && absDirection.x >= absDirection.z)
            return direction.x >= 0 ? BlockFace.Right : BlockFace.Left;

        if (absDirection.y >= absDirection.x && absDirection.y >= absDirection.z)
            return direction.y >= 0 ? BlockFace.Top : BlockFace.Bottom;

        return direction.z >= 0 ? BlockFace.Front : BlockFace.Back;
    }

    #endregion

    [SerializeField] private int _blockID;
    [SerializeField] private Vector3Int _gridPos;
    [SerializeField] private PuzzleBlockManager _puzzleBlockManager;
    [SerializeField] private bool _isStartBlock;
    [SerializeField] private Outline _outline;
    [SerializeField] private VoidEventChannelSO _onAnyPuzzleBlockChangeState;

    [SerializeField] private bool _isPreviewBlock = false;

    public PuzzleBlockManager PuzzleBlockManager => _puzzleBlockManager;
    public bool IsStable => _isActing == false;
    public bool IsStartBlock => _isStartBlock;
    public int BlockID => _blockID;
    public Vector3Int GridPos => _gridPos;

    private bool _isInitialized;
    private bool _isActing;

    private void Awake()
    {
        _outline.enabled = false;
        if(_isStartBlock)
            _isInitialized = true;
    }

    private void OnDestroy()
    {
        _onAnyPuzzleBlockChangeState.RaiseEvent();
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
        this.transform.localScale = Vector3.one * 0.5f;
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
        _onAnyPuzzleBlockChangeState.RaiseEvent();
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

    public BlockFace GetHitLocalFace(RaycastHit hit)
    {
        //Lấy pháp tuyến của bề mặt mà hit chiếu trúng, rồi chuyển sang hướng local của block này
        Vector3 localNormal = transform.InverseTransformDirection(hit.normal).normalized;

        float maxDot = float.MinValue;
        BlockFace result = BlockFace.None;

        CheckFace(localNormal, Vector3.forward, BlockFace.Front, ref maxDot, ref result);
        CheckFace(localNormal, Vector3.back, BlockFace.Back, ref maxDot, ref result);

        CheckFace(localNormal, Vector3.right, BlockFace.Right, ref maxDot, ref result);
        CheckFace(localNormal, Vector3.left, BlockFace.Left, ref maxDot, ref result);

        CheckFace(localNormal, Vector3.up, BlockFace.Top, ref maxDot, ref result);
        CheckFace(localNormal, Vector3.down, BlockFace.Bottom, ref maxDot, ref result);

        return result;
    }

    public BlockFace GetWorldFace(BlockFace localFace)
    {
        Vector3 worldDirection = transform.TransformDirection(
            GetFaceDirection(localFace)
        );

        return GetFaceFromDirection(worldDirection);
    }

    private void CheckFace(
        Vector3 normal,
        Vector3 faceDirection,
        BlockFace face,
        ref float maxDot,
        ref BlockFace result)
    {
        float dot = Vector3.Dot(normal, faceDirection);

        if (dot > maxDot)
        {
            maxDot = dot;
            result = face;
        }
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

        StartCoroutine(PlayScaling(0, 1));
    }

    public void RecallBlock()
    {
        if (_isActing)
            return;

        this.GetComponent<Collider>().enabled = false;
        StartCoroutine(PlayScaling(1, 0));
        Destroy(this.gameObject, 0.25f);
    }

    private IEnumerator PlayScaling(float from, float to)
    {
        _isActing = true;

        float elapsed = 0f;
        float rotateDuration = 0.25f;

        while (elapsed < rotateDuration)
        {
            elapsed += Time.deltaTime;

            float t = Mathf.Clamp01(elapsed / rotateDuration);

            transform.localScale = Vector3.one * Mathf.MoveTowards(from, to, t);
            _onAnyPuzzleBlockChangeState.RaiseEvent();

            yield return null;
        }

        transform.localScale = Vector3.one;

        _isActing = false;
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

        Quaternion targetRotation = deltaRotation * transform.rotation;

        StartCoroutine(PlayRotate(targetRotation));
    }

    private IEnumerator PlayRotate(Quaternion to)
    {
        _isActing = true;

        Quaternion from = transform.rotation;
        float elapsed = 0f;
        float rotateDuration = 0.25f;

        while (elapsed < rotateDuration)
        {
            elapsed += Time.deltaTime;

            float t = Mathf.Clamp01(elapsed / rotateDuration);

            transform.rotation = Quaternion.Slerp(from, to, t);
            _onAnyPuzzleBlockChangeState.RaiseEvent();

            yield return null;
        }

        transform.rotation = to;

        _isActing = false;
    }

    
}
