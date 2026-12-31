using UnityEditor.Overlays;
using UnityEngine;

public class ResetButton : MonoBehaviour
{
    public void ResetData()
    {
        SaveManager.ResetAllLevels();
    }
}
