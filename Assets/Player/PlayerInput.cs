using UnityEngine;

public class PlayerInput : MonoBehaviour
{
    [HideInInspector] public Vector2 moveInput;

    [HideInInspector] public bool jumpPressed;
    [HideInInspector] public bool dashPressed;

    [HideInInspector] public bool crouchPressed;
    [HideInInspector] public bool crouchHeld;

    void Update()
    {
        moveInput.x = Input.GetAxisRaw("Horizontal");
        moveInput.y = Input.GetAxisRaw("Vertical");
        jumpPressed = Input.GetKeyDown(KeyCode.Space);
        dashPressed = Input.GetKeyDown(KeyCode.LeftShift);
        crouchPressed = Input.GetKeyDown(KeyCode.LeftControl);
        crouchHeld = Input.GetKey(KeyCode.LeftControl);
    }
}