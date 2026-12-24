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

    [Min(0f)]
    public float ropeSteeringTriggerAngle = 1f;
    private float ropeStartYaw;



    internal void BeginRopeSteeringInput()
    {
        waitingForAimToEnd = Input.GetAxisRaw("Mouse X") != 0f;
        ropeStartYaw = transform.eulerAngles.y;
    }

    public bool RopeSteeringInput
    {
        get
        {
            float mouseX = Input.GetAxisRaw("Mouse X");

            if (waitingForAimToEnd)
            {
                ropeStartYaw = transform.eulerAngles.y;

                if (mouseX == 0f)
                    waitingForAimToEnd = false;
            }

            float yawDelta = Mathf.Abs(
                Mathf.DeltaAngle(
                    ropeStartYaw,
                    transform.eulerAngles.y
                )
            );

            bool result =
                (!waitingForAimToEnd &&
                 yawDelta >= ropeSteeringTriggerAngle) ||
                Input.GetKeyDown(KeyCode.A) ||
                Input.GetKeyDown(KeyCode.D);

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