using UnityEngine;

public class PlaceableBlockHitBox : MonoBehaviour
{
    public static PlaceableBlockHitBox RaycastPuzzleBlockControler(Vector2 pointerScreenPosition)
    {
        Ray ray = Camera.main.ScreenPointToRay(pointerScreenPosition);

        if (Physics.Raycast(ray, out RaycastHit hit, 30, LayerMask.GetMask("PlaceableBlockHitBox")))
        {
            PlaceableBlockHitBox block = hit.collider.GetComponent<PlaceableBlockHitBox>();

            return block;
        }
        return null;
    }

    [SerializeField] Vector3Int _gridPos;

    public Vector3Int GridPos => _gridPos;

    public void SetGridPos(Vector3Int gridPos, float cellSize)
    {
        _gridPos = gridPos;
        this.transform.position = new Vector3(gridPos.x, gridPos.y, gridPos.z) * cellSize;
    }
}
