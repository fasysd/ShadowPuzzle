using System;
using UnityEngine;

[CreateAssetMenu(menuName = "Events/Bool Event Channel")]
public class BoolEnventChannelSO : ScriptableObject
{
    public event Action<float> OnEventRaised;
    public void RaiseEvent(float value) => OnEventRaised?.Invoke(value);
}
