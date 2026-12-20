using UnityEngine;

public class PlayerInput : MonoBehaviour
{
    [HideInInspector] public Vector2 moveInput;

    [HideInInspector] public bool jumpPressed;
    [HideInInspector] public bool dashPressed;

    [HideInInspector] public bool crouchPressed;
    [HideInInspector] public bool crouchHeld;

      // Momentum Rush
    [HideInInspector] public bool momentumPressed;
    [HideInInspector] public bool momentumReleased;
    [HideInInspector] public bool momentumHeld;

    // 按查询帧读取，避免切换请求跨越脱绳帧。
    public bool ropeSwitchPressed => Input.GetMouseButtonDown(3);
    public bool ropeReleased => Input.GetKeyUp(KeyCode.R);
    public bool RopeSteeringInput =>
        Input.GetAxisRaw("Mouse X") != 0f || Input.GetAxisRaw("Horizontal") != 0f;

    void Update()
    {
        moveInput.x = Input.GetAxisRaw("Horizontal");
        moveInput.y = Input.GetAxisRaw("Vertical");

        jumpPressed = Input.GetKeyDown(KeyCode.Space);
        dashPressed = Input.GetKeyDown(KeyCode.LeftShift);
        
        crouchPressed = Input.GetKeyDown(KeyCode.Q);
        crouchHeld = Input.GetKey(KeyCode.Q);

         // 右键技能

        momentumPressed =
            Input.GetMouseButtonDown(1);


        momentumReleased =
            Input.GetMouseButtonUp(1);


        momentumHeld =
            Input.GetMouseButton(1);

    }
}