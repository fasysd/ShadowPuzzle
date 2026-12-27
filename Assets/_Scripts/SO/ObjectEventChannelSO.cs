using System;
using UnityEngine;

[CreateAssetMenu(menuName = "Events/Object Event Channel")]
public class ObjectEventChannelSO : ScriptableObject
{
    public event Action<object> OnEventRaised;
    public void RaiseEvent(object value) => OnEventRaised?.Invoke(value);
}
