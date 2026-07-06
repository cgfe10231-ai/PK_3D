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

    [Header("Wall Exit Buffer")]
    public float wallExitCooldown = 0.15f;
    public float wallExitTimer;




    [HideInInspector] public CharacterController controller;

    [HideInInspector] public Vector3 velocity; 

    [HideInInspector] public float jumpBufferCounter;
    [HideInInspector] public float coyoteCounter;

    [HideInInspector] public bool isDashing;

    [HideInInspector] public GrapplePoint currentGrapple;

    [HideInInspector] public bool isStateLocked;
    [HideInInspector] public bool isWallRunning;
    // [HideInInspector] public Vector3 wallNormal;

    // 绳索优先级
    [HideInInspector]
    public bool ropeOverrideMovement;

    [HideInInspector]
    // public Vector3 currentVelocity;
    private Vector3 lastPosition;

// 初始化
    private PlayerStateMachine stateMachine;
    public float baseHeight;
    public float baseCenterY;
    public RunState runState;
    public JumpState jumpState;
    public DashState dashState;

    public SlideState slideState;
    public CrouchState crouchState;


    private float lockTimer;

    public WallRunState wallRunState;

    public float wallRunLockTimer;
    public float wallRunLockTime = 0.2f;

    public WallRunCamera cameraController;

    public RopeController ropeController;
    // 拿数据库数据
    public PlayerMotionData motionData;
    
    public PlayerEnvironmentSensor sensor;
    public RunCamera runCamera;
    public PlayerInput inputData;




    void Start()
    {
        controller = GetComponent<CharacterController>();
        motionData = GetComponent<PlayerMotionData>();
        sensor = GetComponent<PlayerEnvironmentSensor>();
        // 最后位置 初始化
        lastPosition = transform.position;
        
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
        // 其他初始化
        stateMachine.SwitchState(runState);
        inputData = GetComponent<PlayerInput>();
    }

    void Update()
    {
    // 绳索  不要删
        ropeController.Update();
        isCrouchingInput = inputData.crouchHeld;


        float bottom =
        transform.position.y
        + controller.center.y
        - controller.height / 2f;

   
        // ===== 墙跑意图缓冲 =====
        bool hasInput = inputData.moveInput.sqrMagnitude > 0.01f;

        bool nearWall = rayDebugger.CheckWall(out _);

        if (!sensor.isGrounded && hasInput && nearWall)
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

        if (wallExitTimer > 0)
        {
            wallExitTimer -= Time.deltaTime;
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


        if (inputData.crouchPressed)
            TrySlide();

        if (inputData.jumpPressed)
            jumpBufferCounter = jumpBufferTime;
        else
            jumpBufferCounter -= Time.deltaTime;

        if (sensor.isGrounded)
        {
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
    
            }
        }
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
        if (sensor.isGrounded && !isDashing && motionData.currentSpeed > 0.1f)
        {
            SwitchToSlide();
        }
    }

    public void SetControllerHeight(float newHeight)
    {
        // 传入目标高度、原始身高、基础中心偏移
        sensor.RecomputeHeight(newHeight, baseHeight, baseCenterY);
    }

    public void SwitchToCrouch()
    {
        Debug.Log("<color=red>SwitchToCrouch()</color>");
        stateMachine.SwitchState(crouchState);
    }

    public void StartGrapple(Vector3 target)
    {
        isGrappling = true;
        grappleTimer = 0f;
        grappleStart = transform.position;
        grappleTarget = target;
        isStateLocked = true;
    }

    public IPlayerState GetCurrentState() { return stateMachine.currentState; }

    public void SwitchToWallRun()
    {
        stateMachine.SwitchState(wallRunState);
        wallRunLockTimer = wallRunLockTime;

    }
// 镜头射线检测
    public Camera MainCamera
    {
        get
        {
            return runCamera.cam;
        }
    }

   // ===== 状态机实时 Debug 显示 UI =====
    private void OnGUI()
    {
    // 1. 设置大号、清晰、带背景的文本样式
        GUIStyle style = new GUIStyle();
        style.fontSize = 20; 
        style.fontStyle = FontStyle.Bold;
        
        Texture2D bgTex = new Texture2D(1, 1);
        bgTex.SetPixel(0, 0, new Color(0f, 0f, 0f, 0.7f)); // 加深背景到70%透明度
        bgTex.Apply();
        style.normal.background = bgTex;
        style.normal.textColor = Color.white;

        // 2. 核心数据获取
        string playerStateName = (stateMachine?.currentState != null) ? stateMachine.currentState.GetType().Name : "NULL";
        
        // --- 新增：获取垂直速度数值 ---
        float verticalY = motionData != null ? motionData.gravityVelocity.y : 0f;
        string groundedStatus = sensor != null ? sensor.isGrounded.ToString() : "Unknown";

        // 3. 拼装显示字符串
        string displayText = $"[玩家状态]: {playerStateName}\n" +
                             $"[垂直速度 Y]: <color=yellow>{verticalY:F2}</color>\n" +
                             $"[是否接地]: {groundedStatus}";

        // 4. 绘制到屏幕左上角 (调大高度以容纳新加的 Debug 信息)
        GUI.Box(new Rect(20, 20, 300, 110), displayText, style);
    
    }
}

