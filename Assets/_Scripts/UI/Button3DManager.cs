using TMPro.EditorUtilities;
using UnityEngine;
using UnityEngine.InputSystem;

public class Button3DManager : MonoBehaviour
{
    private Button3DController _hoveringButton;
    private void Update()
    {
        Ray ray = Camera.main.ScreenPointToRay(Mouse.current.position.ReadValue());
        if (Physics.Raycast(ray, out RaycastHit hit, 30, LayerMask.GetMask("Button3D", "GlowButton3D")))
        {
            Button3DController button = hit.collider.GetComponent<Button3DController>();
            if (button != null)
            {
                if (button != _hoveringButton)
                {
                    _hoveringButton = button;
                    _hoveringButton.SetHovered(true);
                }

                if (Mouse.current.leftButton.wasPressedThisFrame)
                {
                    _hoveringButton.Press();
                }
                else if (Mouse.current.leftButton.wasReleasedThisFrame)
                {
                    _hoveringButton.Release();
                }
            }
        }
        else
        {
            if (_hoveringButton != null)
            {
                _hoveringButton.SetHovered(false);
                _hoveringButton = null;
            }
        }
    }
}
