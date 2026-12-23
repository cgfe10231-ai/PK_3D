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
    // 原判定保持短路顺序，记录本次求值读到的轴值。
    // public bool RopeSteeringInput =>
    //     Input.GetAxisRaw("Mouse X") != 0f || Input.GetAxisRaw("Horizontal") != 0f;
    private bool waitingForAimToEnd;

    internal void BeginRopeSteeringInput()
    {
        waitingForAimToEnd = Input.GetAxisRaw("Mouse X") != 0f;
    }

    public bool RopeSteeringInput
    {
        get
        {
            float mouseX = Input.GetAxisRaw("Mouse X");
            // float horizontal = 0f;
            // bool result = mouseX != 0f || (horizontal = Input.GetAxisRaw("Horizontal")) != 0f;
            if (mouseX == 0f)
                waitingForAimToEnd = false;
            bool result = (!waitingForAimToEnd && mouseX != 0f) ||
                Input.GetKeyDown(KeyCode.A) || Input.GetKeyDown(KeyCode.D);
            if (RopeRuntimeTrace.Active)
            {
                const bool readHorizontal = false;
                float sample = Input.GetAxisRaw("Horizontal");
                RopeRuntimeTrace.Line("RopeSteeringInput", $"mouseX={mouseX:G9} mouseY={Input.GetAxisRaw("Mouse Y"):G9} horizontal={sample:G9} horizontalUsed={readHorizontal} waitingForAimToEnd={waitingForAimToEnd} aDown={Input.GetKeyDown(KeyCode.A)} dDown={Input.GetKeyDown(KeyCode.D)} aHeld={Input.GetKey(KeyCode.A)} dHeld={Input.GetKey(KeyCode.D)} moveX={moveInput.x:G9} result={result}");
            }
            return result;
        }
    }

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

        RopeRuntimeTrace.Sample(this);

    }
}