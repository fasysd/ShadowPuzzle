using System.Linq;
using UnityEngine;

public class PlaceableBlockHitBox : MonoBehaviour
{
    public static PlaceableBlockHitBox RaycastPlaceableBlockHitBox(Vector2 pointerScreenPosition)
    {
        Ray ray = Camera.main.ScreenPointToRay(pointerScreenPosition);

        int layerMask = LayerMask.GetMask(
            "PlaceableBlockHitBox",
            "PuzzleBlock",
            "GlowPuzzleBlock"
        );

        if (Physics.Raycast(ray, out RaycastHit hit, 40f, layerMask))
        {
            // Nếu collider đầu tiên thuộc PuzzleBlock thì không chọn gì
            if (hit.collider.gameObject.layer == LayerMask.NameToLayer("PuzzleBlock") || hit.collider.gameObject.layer == LayerMask.NameToLayer("GlowPuzzleBlock"))
                return null;

            return hit.collider.GetComponent<PlaceableBlockHitBox>();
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

    private void LateUpdate()
    {
        Transform cam = Camera.main.transform;

        transform.rotation = Quaternion.LookRotation(
            transform.position - cam.position,
            cam.up
        );
    }
}
