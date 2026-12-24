using System;
using UnityEngine;

[CreateAssetMenu(menuName = "Events/GameObject Event Channel")]
public class GameobjectEnventChannelSO : ScriptableObject
{
    public event Action<GameObject> OnEventRaised;
    public void RaiseEvent(GameObject value) => OnEventRaised?.Invoke(value);
}
