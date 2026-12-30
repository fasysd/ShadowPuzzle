using UnityEngine;
using UnityEngine.Events;

public class Button3DController : MonoBehaviour
{
    [SerializeField] Outline _outline;
    [SerializeField] UnityEvent _onHoverStarted;
    [SerializeField] UnityEvent _onHoverEnded;
    [SerializeField] UnityEvent _onClicked;

    private bool _hasPressed;

    private void Awake()
    {
        _outline.enabled = false;
    }

    public void SetHovered(bool enable)
    {
        if(_outline.enabled != enable)
        {
            _outline.enabled = enable;
            _hasPressed = false;
            this.gameObject.layer = LayerMask.NameToLayer("Button3D");
            
            if(_outline.enabled)
                _onHoverStarted?.Invoke();
            else
                _onHoverEnded?.Invoke();
        }
    }

    public void Press()
    {
        if (!_hasPressed)
        {
            _hasPressed = true;
            this.gameObject.layer = LayerMask.NameToLayer("GlowButton3D");
        }
    }

    public void Release()
    {
        if (_hasPressed)
        {
            _onClicked.Invoke();
            _hasPressed = false;
            this.gameObject.layer = LayerMask.NameToLayer("Button3D");
            Debug.Log(this.name);
        }
    }
}
