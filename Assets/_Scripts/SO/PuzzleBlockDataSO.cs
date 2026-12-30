using UnityEngine;

[CreateAssetMenu(fileName = "PuzzleBlockDataSO", menuName = "PuzzleBlockDataSO")]
public class PuzzleBlockDataSO : ScriptableObject
{
    [SerializeField] private string _displayName;
    [SerializeField] private Sprite _displayImage;
    [SerializeField] private PuzzleBlockController _prefab;

    public string DisplayName => _displayName;
    public Sprite DisplayImage => _displayImage;
    public PuzzleBlockController Prefab => _prefab;
}
