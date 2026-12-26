using System.Linq;
using UnityEngine;

public class PlaceableBlockHitBox : MonoBehaviour
{
    public static PlaceableBlockHitBox RaycastPlaceableBlockHitBoxSuitable(Vector2 pointerScreenPosition)
    {
        Ray ray = Camera.main.ScreenPointToRay(pointerScreenPosition);

        int layerMask = LayerMask.GetMask("PlaceableBlockHitBox", "PuzzleBlock");

        RaycastHit[] hits = Physics.RaycastAll(ray, 30f, layerMask);

        // Tìm PuzzleBlockController đầu tiên mà Ray gặp
        float firstBlockDistance = float.MaxValue;

        foreach (RaycastHit hit in hits)
        {
            PuzzleBlockController block = hit.collider.GetComponent<PuzzleBlockController>();

            if (block != null)
            {
                firstBlockDistance = Mathf.Min(firstBlockDistance, hit.distance);
            }
        }

        // Tìm HitBox gần đường Ray nhất, nhưng phải nằm trước Block
        PlaceableBlockHitBox nearestHitBox = null;
        float minDistance = float.MaxValue;

        foreach (RaycastHit hit in hits)
        {
            if (hit.distance >= firstBlockDistance)
                continue;

            PlaceableBlockHitBox hitBox = hit.collider.GetComponentInParent<PlaceableBlockHitBox>();

            if (hitBox == null)
                continue;

            Vector3 offset = hitBox.transform.position - ray.origin;

            float distance = Vector3.Cross(offset, ray.direction).magnitude;

            if (distance < minDistance)
            {
                minDistance = distance;
                nearestHitBox = hitBox;
            }
        }

        return nearestHitBox;
    }

    [SerializeField] Vector3Int _gridPos;

    public Vector3Int GridPos => _gridPos;

    public void SetGridPos(Vector3Int gridPos, float cellSize)
    {
        _gridPos = gridPos;
        this.transform.position = new Vector3(gridPos.x, gridPos.y, gridPos.z) * cellSize;
    }
}
