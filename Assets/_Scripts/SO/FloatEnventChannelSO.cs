using System;
using UnityEngine;

[CreateAssetMenu(menuName = "Events/Float Event Channel")]
public class FloatEnventChannelSO : ScriptableObject
{
    public event Action<float> OnEventRaised;
    public void RaiseEvent(float value) => OnEventRaised?.Invoke(value);
}
