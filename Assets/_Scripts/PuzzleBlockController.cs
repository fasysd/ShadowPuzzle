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

    public static PuzzleBlockController RaycastFacePuzzleBlockControler(Vector2 pointerScreenPosition, out BlockFace face)
    {
        Ray ray = Camera.main.ScreenPointToRay(pointerScreenPosition);

        if (Physics.Raycast(ray, out RaycastHit hit))
        {
            PuzzleBlockController block = hit.collider.GetComponent<PuzzleBlockController>();
            if(block != null) face = block.GetHitLocalFace(hit);
            else face = BlockFace.None;

            return block;
        }

        face = BlockFace.None;
        return null;
    }

    #endregion

    [SerializeField] private Outline _outline;
    [SerializeField] private VoidEventChannelSO _onAnyPuzzleBlockChangeState;

    public bool CanAction => _isRotating == false;

    private bool _isRotating;

    private void Awake()
    {
        _outline.enabled = false;
    }

    public void SetEditing(bool enable)
    {
        _outline.enabled = enable;
    }

    public BlockFace GetHitLocalFace(RaycastHit hit)
    {
        Vector3 localNormal = transform.InverseTransformDirection(hit.normal);

        // Tìm hướng gần nhất trong 6 hướng
        Vector3 absNormal = new Vector3(
            Mathf.Abs(localNormal.x),
            Mathf.Abs(localNormal.y),
            Mathf.Abs(localNormal.z)
        );

        if (absNormal.x >= absNormal.y && absNormal.x >= absNormal.z)
            return localNormal.x >= 0 ? BlockFace.Right : BlockFace.Left;

        if (absNormal.y >= absNormal.x && absNormal.y >= absNormal.z)
            return localNormal.y >= 0 ? BlockFace.Top : BlockFace.Bottom;

        return localNormal.z >= 0 ? BlockFace.Front : BlockFace.Back;
    }

    public void RotateBlock(BlockRotateDirection direction)
    {
        if (_isRotating)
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
        _isRotating = true;

        Quaternion from = transform.rotation;
        float elapsed = 0f;
        float rotateDuration = 0.5f;

        while (elapsed < rotateDuration)
        {
            elapsed += Time.deltaTime;

            float t = Mathf.Clamp01(elapsed / rotateDuration);

            transform.rotation = Quaternion.Slerp(from, to, t);
            _onAnyPuzzleBlockChangeState.RaiseEvent();

            yield return null;
        }

        transform.rotation = to;

        _isRotating = false;
    }
}
