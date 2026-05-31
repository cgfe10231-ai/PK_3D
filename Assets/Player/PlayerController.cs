using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviour
{
    [Header("Move")]
    public float speed = 6f;

    [Header("Jump")]
    public float jumpForce = 8f;
    public float gravity = -20f;

    [Header("Ground Check")]
    public Transform groundCheck;
    public float groundDistance = 0.1f;
    public LayerMask groundMask;

    [Header("Jump Feel")]
    public float jumpBufferTime = 0.2f;
    public float coyoteTime = 0.1f;

    [Header("Dash")]
    public float dashSpeed = 15f;
    public float dashTime = 0.2f;

    [Header("Camera")]
    public Camera playerCamera;
    public float normalFOV = 60f;
    public float dashFOV = 80f;
    public float fovSpeed = 10f;

    [Header("Slide Settings")] // 新增：滑铲参数面板
    public float slideSpeed = 12f;
    public float slideTime = 0.6f;
    public float slideDeceleration = 10f;

    [Header("Slide Curve")]
    public AnimationCurve slideSpeedCurve;

    public bool isCrouchingInput;   // 是否按住Ctrl

    [Header("Grapple")]
    public float grappleSpeed = 20f;
    public float grappleDuration = 0.25f;
    private bool isGrappling;
    private float grappleTimer;
    private Vector3 grappleStart;
    private Vector3 grappleTarget;

    [Header("Wall Run Settings")]
    public float wallRunSpeed = 8f;            // 墙跑时的水平移动速度
    public float wallCheckDistance = 1.5f;     // 检测墙壁的射线长度
    public float wallGravity = -5f;            // 贴墙时的重力（通常比普通重力小，模拟摩擦力）
    public LayerMask wallLayer;                // 定义哪些层级属于“可跑墙面”
    
    [Header("Wall Run Stability")]
    public float wallStickTime = 0.15f;        // 离开墙面后的缓冲容错时间（防止抖动）
    public float wallTimer;                    // 缓冲计时器（运行时记录用）
    public float wallStickForce = 10f;          // 将玩家压向墙面的吸附力

    [Header("Wall Run Physics")]
    public float verticalInfluenceStrength = 5f; // 垂直动量对墙跑的影响力
    public float exitVelocityDamp = 0.3f;        // 离开墙面时的速度阻尼（0-1之间）

    [Header("Wall Jump Lock")]
    public float wallJumpLockTime = 0.2f;
    public float wallJumpLockTimer;

    [Header("Wall Jump Tuning")]
    public float wallJumpNormalForce = 1.2f;
    public float wallJumpUpForce = 1.0f;
    public float wallJumpForwardForce = 0.5f;

    [Header("Wall Jump Velocity")]
    public float wallJumpStrength = 10f;
    public float wallJumpMomentumKeep = 0.3f;

    [Header("Wall Run Buffer")]
    public float wallRunBufferTime = 0.15f;  // 缓冲时间
    public float wallRunBufferTimer;

    [Header("Wall Run Jump Gate")]
    public float jumpToWallRunTime = 0.25f;
    public float jumpToWallRunTimer;

    [Header("Detector")]
    public PlayerRayDebugger rayDebugger;


    // 绳索模块

    [Header("Rope")]
    public RopeData currentRope;
    public Transform ropeOrigin;

    // 层级过滤
    [Header("Rope Detect")]
    public LayerMask ropeLayer;




    [HideInInspector] public CharacterController controller;
    [HideInInspector] public Vector3 velocity;
    [HideInInspector] public bool isGrounded;

    [HideInInspector] public float jumpBufferCounter;
    [HideInInspector] public float coyoteCounter;

    [HideInInspector] public bool isDashing;

    [HideInInspector] public float currentSpeed;
    [HideInInspector] public GrapplePoint currentGrapple;

    [HideInInspector] public bool isStateLocked;
    [HideInInspector] public bool isWallRunning;
    [HideInInspector] public Vector3 wallNormal;

    // 绳索优先级
    [HideInInspector]
    public bool ropeOverrideMovement;

    private PlayerStateMachine stateMachine;
    public float baseHeight;
    public float baseCenterY;
    public RunState runState;
    public JumpState jumpState;
    public DashState dashState;

    public SlideState slideState;
    public CrouchState crouchState;
    public float targetFov;
    public bool isOnSlope;
    public float slopeAngle;
    private float lockTimer;

    public WallRunState wallRunState;

    public float wallRunLockTimer;
    public float wallRunLockTime = 0.2f;

    public WallRunCamera cameraController;

    public RopeController ropeController;





    void Start()
    {
        controller = GetComponent<CharacterController>();
        
        baseHeight = controller.height;
        baseCenterY = controller.center.y;

        stateMachine = new PlayerStateMachine();

        runState = new RunState(this);
        jumpState = new JumpState(this);
        dashState = new DashState(this);
        slideState = new SlideState(this);
        crouchState = new CrouchState(this);
        wallRunState = new WallRunState(this);
        // 绳索初始化
        ropeController = new RopeController(this);
        stateMachine.SwitchState(runState);
    }

    void Update()
    {
    // 绳索  不要删
        ropeController.Update();

        float bottom =
        transform.position.y
        + controller.center.y
        - controller.height / 2f;

   
        // ===== 墙跑意图缓冲 =====
        bool hasInput = Mathf.Abs(Input.GetAxis("Horizontal")) > 0.1f ||
                        Mathf.Abs(Input.GetAxis("Vertical")) > 0.1f;

        bool nearWall = rayDebugger.CheckWall(out _);

        if (!isGrounded && hasInput && nearWall)
        {
            wallRunBufferTimer = wallRunBufferTime;
        }
        else
        {
            wallRunBufferTimer -= Time.deltaTime;
        }
        //窗口筛选
        if (jumpToWallRunTimer > 0)
        {
            jumpToWallRunTimer -= Time.deltaTime;
        }

        // 🔴 墙跳锁
        if (wallJumpLockTimer > 0)
        {
            wallJumpLockTimer -= Time.deltaTime;
        }


        // ===== Grapple =====
        if (isGrappling)
        {
            grappleTimer += Time.deltaTime;

            float t = grappleTimer / grappleDuration;
            t = Mathf.Clamp01(t);
            t = t * t * (3f - 2f * t);

            Vector3 pos = Vector3.Lerp(grappleStart, grappleTarget, t);

            controller.enabled = false;
            transform.position = pos;
            controller.enabled = true;

            if (t >= 1f)
            {
                isGrappling = false;
                isStateLocked = false;
            }

            return;


            
        }

        // ===== 输入 =====
        isCrouchingInput = Input.GetKey(KeyCode.LeftControl);

        if (Input.GetKeyDown(KeyCode.LeftControl))
            TrySlide();

        if (Input.GetKeyDown(KeyCode.Space))
            jumpBufferCounter = jumpBufferTime;
        else
            jumpBufferCounter -= Time.deltaTime;

        // ===== 地面 =====
        isGrounded = Physics.CheckSphere(groundCheck.position, groundDistance, groundMask);
        CheckSlope();


        if (isGrounded && velocity.y < 0)
        {
            velocity.y = -2f;
            // Debug.Log("加重力了  我的锅");
            coyoteCounter = coyoteTime;
        }
        else
        {
            coyoteCounter -= Time.deltaTime;
        }

        // ===== 状态机 =====
        if (!isStateLocked)
            stateMachine.Update();

     
    //  绳索优先级覆盖
        if (!ropeOverrideMovement)
        {
            if (!isWallRunning)
            {
                if (!isGrounded)
                {
                    velocity.y += gravity * Time.deltaTime;
                }

                if (!isGrounded)
                {
                    Vector3 finalMove = new Vector3(0, velocity.y, 0);
                    controller.Move(finalMove * Time.deltaTime);
                }
            }
        }


// 不要碰这个注释   不要碰 
        // else
        // {
        //     velocity.y = wallGravity; //
        // }

        

        // ===== FOV =====
        float targetFOV = isDashing ? dashFOV : normalFOV;

        playerCamera.fieldOfView = Mathf.Lerp(
            playerCamera.fieldOfView,
            targetFOV,
            fovSpeed * Time.deltaTime
        );

// Debug.Log(transform.position);
    }

    public void CheckSlope()
    {
        RaycastHit hit;
        if (Physics.Raycast(transform.position, Vector3.down, out hit, 1.5f))
        {
            slopeAngle = Vector3.Angle(hit.normal, Vector3.up);
            isOnSlope = slopeAngle > 5f;
        }
        else
        {
            isOnSlope = false;
        }
    }

    public void Move(Vector3 move)
    {
        currentSpeed = move.magnitude * speed;
        controller.Move(move * speed * Time.deltaTime);
    }

    public void Jump()
    {
        velocity.y = jumpForce;
        jumpBufferCounter = 0;
        coyoteCounter = 0;

          // 🔴 核心：开启墙跑窗口
    jumpToWallRunTimer = jumpToWallRunTime;
    }

    public void SwitchToRun()
    {
        if (isStateLocked ) return;
        stateMachine.SwitchState(runState);
    }

    public void SwitchToJump()
    {
        if (isStateLocked) return;
        stateMachine.SwitchState(jumpState);
    }

    public void SwitchToDash() { stateMachine.SwitchState(dashState); }
    public void SwitchToSlide() { stateMachine.SwitchState(slideState); }
    
    public void TryDash() { SwitchToDash(); }

    public void TrySlide()
    {
        if (isGrounded && !isDashing && currentSpeed > 0.1f)
        {
            SwitchToSlide();
        }
    }

    public void SetControllerHeight(float newHeight)
    {
        float bottom = transform.position.y + baseCenterY - baseHeight / 2f;
        controller.height = newHeight;
        float newCenterY = bottom + newHeight / 2f - transform.position.y;
        controller.center = new Vector3(0, newCenterY, 0);
    }

    public bool CanStand()
    {
        float radius = controller.radius;
        float targetHeight = 2.0f; 
        Vector3 bottom = transform.position + Vector3.up * radius;
        Vector3 top = bottom + Vector3.up * (targetHeight - radius * 2);
        return !Physics.CheckCapsule(bottom, top, radius, groundMask);
    }

    public void SwitchToCrouch() { stateMachine.SwitchState(crouchState); }

    public void StartGrapple(Vector3 target)
    {
        isGrappling = true;
        grappleTimer = 0f;
        grappleStart = transform.position;
        grappleTarget = target;
        isStateLocked = true;
    }

    public IPlayerState GetCurrentState() { return stateMachine.currentState; }


    public bool CheckWallBelow()
    {

        RaycastHit hit;

        Vector3 origin = transform.position + Vector3.up * 0.2f;

        // 👉 向玩家“贴墙方向”检测
        if (Physics.Raycast(origin, -wallNormal, out hit, 1.2f, wallLayer))
        {
            return true;
        }

        return false;
    }
    // --- MODIFIED BY GEMINI END ---

    public void SwitchToWallRun()
    {
        stateMachine.SwitchState(wallRunState);
        wallRunLockTimer = wallRunLockTime;

    }
   // ===== 状态机实时 Debug 显示 UI =====
    private void OnGUI()
    {
        // 1. 设置大号、清晰、带背景的文本样式
        GUIStyle style = new GUIStyle();
        style.fontSize = 24; // 大字体
        style.fontStyle = FontStyle.Bold;
        
        // 创建一个好看的半透明灰色背景框，防止在亮色场景（如天空）下看不见字
        Texture2D bgTex = new Texture2D(1, 1);
        bgTex.SetPixel(0, 0, new Color(0f, 0f, 0f, 0.6f)); // 60% 黑色透明
        bgTex.Apply();
        style.normal.background = bgTex;

        // 2. 获取并安全解析【玩家动作状态机】的当前状态名
        string playerStateName = "NULL (未初始化)";
        if (stateMachine != null && stateMachine.currentState != null)
        {
            // 通过 GetType().Name 直接拿到类名（如: RunState, SlideState）
            playerStateName = stateMachine.currentState.GetType().Name;
        }

        // 3. 获取并安全解析【绳索状态机】的当前状态名
        string ropeStateName = "NULL (未初始化)";
        if (ropeController != null && ropeController.stateMachine != null && ropeController.stateMachine.currentState != null)
        {
            ropeStateName = ropeController.stateMachine.currentState.GetType().Name;
        }

        // 4. 拼装显示字符串
        string displayText = $" [玩家状态]: {playerStateName} \n [绳索状态]: {ropeStateName} ";

        // 根据当前的优先级覆盖标志，动态给玩家状态变色，提示开发者当前谁在拿控制权
        if (ropeOverrideMovement)
        {
            style.normal.textColor = Color.yellow; // 绳索接管时显示黄色警告
            displayText += "\n ⚠️ 运动控制已被绳索接管 (ropeOverrideMovement = true) ";
        }
        else
        {
            style.normal.textColor = Color.green;  // 正常控制显示绿色
        }

        // 5. 绘制到屏幕左上角 (坐标：x=20, y=20, 宽=450, 高=90)
        GUI.Box(new Rect(20, 20, 450, 90), displayText, style);
    }
}

