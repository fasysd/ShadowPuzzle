using UnityEngine;

public class GameController : MonoBehaviour
{
    [SerializeField] Vector3 _rootPosGird = Vector3.zero;
    [SerializeField] Vector3Int _gridSize = new Vector3Int(7, 7, 7);
    [SerializeField] float _cellSize = 1f;

    private void Update()
    {
        
    }
}
