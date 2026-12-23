using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviour
{

    [Header("Detector")]
    public PlayerRayDebugger rayDebugger;

    // 绳索模块
    [Header("Rope")]
    public RopeData currentRope;
    public RopeData steeringRope;
    public RopeData launchRope;
    public RopeData shortRope;
    public RopeData breakRope;
    public Transform ropeOrigin;

    // 层级过滤
    [Header("Rope Detect")]
    public LayerMask ropeLayer;

    [HideInInspector] public CharacterController controller;

    [HideInInspector] public Vector3 velocity; 
    [HideInInspector] public GrapplePoint currentGrapple;

    [HideInInspector]
    private Vector3 lastPosition;

// 初始化和引用
    private PlayerStateMachine stateMachine;
    public PlayerStateMachine StateMachine =>
    stateMachine;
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
    public PlayerMoveConfig moveConfig;
    public PlayerWallConfig wallConfig;
    public PlayerSlideConfig slideConfig;

    public PlayerColliderMotor colliderMotor;
    public PlayerRuntimeData runtime;
    public PlayerStateData state;
    public PlayerWallSystem wallSystem;
    public PlayerJumpSystem jumpSystem;
    public PlayerGrappleMovement grappleMovement;
// 新的技能
    public MomentumAimIndicator aimIndicator;
    public BurstLandingMomentum burstLandingMomentum { get; private set; }
    public MomentumBurstState momentumBurstState;
    public MomentumAimState momentumAimState;
    public MomentumChargeSystem momentumCharge;
    public SecondBurstState secondBurstState;
    public SecondAimState secondAimState;
    public SecondBurstCamera secondBurstCamera;
    public BurstWindowState  burstWindowState;
    public SecondBurstOverlay secondBurstOverlay;
    public SecondAimCoordinateMapper secondAimCoordinateMapper;
    public SecondBezierAim secondBezierAim;
    public GameObject startPoint;
    public GameObject endPoint;

    internal QueryTriggerInteraction wallLayer;


    void Start()
    {

        controller = GetComponent<CharacterController>();
        motionData = GetComponent<PlayerMotionData>();
        sensor = GetComponent<PlayerEnvironmentSensor>();
        inputData = GetComponent<PlayerInput>();
        moveConfig = GetComponent<PlayerMoveConfig>();
        wallConfig = GetComponent<PlayerWallConfig>();
        slideConfig = GetComponent<PlayerSlideConfig>();
        runtime = GetComponent<PlayerRuntimeData>();
        state = GetComponent<PlayerStateData>();
        wallSystem = GetComponent<PlayerWallSystem>();
        jumpSystem = GetComponent<PlayerJumpSystem>();
        colliderMotor = GetComponent<PlayerColliderMotor>();
        grappleMovement = GetComponent<PlayerGrappleMovement>();
        momentumCharge = GetComponent<MomentumChargeSystem>();
        aimIndicator = GetComponent<MomentumAimIndicator>();
        runCamera = GetComponentInChildren<RunCamera>();

        if(secondBurstCamera == null)
        {
            secondBurstCamera = GetComponentInChildren<SecondBurstCamera>();
        }
        if(secondBurstCamera == null && Camera.main != null)
        {
            secondBurstCamera = Camera.main.GetComponent<SecondBurstCamera>();
        }
        

        baseHeight = controller.height;
        baseCenterY = controller.center.y;

        stateMachine = new PlayerStateMachine();

        runState = new RunState(this);
        jumpState = new JumpState(this);
        dashState = new DashState(this);
        slideState = new SlideState(this);
        crouchState = new CrouchState(this);
        wallRunState = new WallRunState(this);
        burstLandingMomentum = new BurstLandingMomentum(this);
        momentumBurstState = new MomentumBurstState(this);
        momentumAimState = new MomentumAimState(this);
        burstWindowState = new BurstWindowState(this);
        secondBurstState = new SecondBurstState(this);
        secondAimState = new SecondAimState(this);
        ropeController = new RopeController(this);

        stateMachine.SwitchState(runState);

        Debug.Log(runtime);
    
    }

    void Update()
    {
    // 绳索  不要删
        RopeRuntimeTrace.Slots("ropeController.Before", this);
        ropeController.Update();
        RopeRuntimeTrace.Slots("ropeController.After", this);
        state.isCrouchingInput = inputData.crouchHeld;

        RopeRuntimeTrace.Slots("wallSystem.Before", this);
        wallSystem.Tick();
        RopeRuntimeTrace.Slots("wallSystem.After", this);
        RopeRuntimeTrace.Slots("jumpSystem.Before", this);
        jumpSystem.Tick();
        RopeRuntimeTrace.Slots("jumpSystem.After", this);
        RopeRuntimeTrace.Slots("grappleMovement.Before", this);
        grappleMovement.Tick();
        RopeRuntimeTrace.Slots("grappleMovement.After", this);

        // HandleMomentumBurstInput();

        // ===== 状态机 =====
        RopeRuntimeTrace.Slots("MainState.Before", this);
        if (!state.isStateLocked && !state.ropeOverrideMovement)
        {
            RopeRuntimeTrace.Stack("MainState.Execute.Stack");
            stateMachine.Update();
        }
        RopeRuntimeTrace.Slots("MainState.After", this);
        //  绳索优先级覆盖
        if (!state.ropeOverrideMovement)
        {
            if (!state.isWallRunning)
            {
    
            }
        }
    }

    public void SwitchToRun()
    {
        if (state.isStateLocked ) return;
        stateMachine.SwitchState(runState);
    }

    public void SwitchToJump()
    {
        if (state.isStateLocked) return;
        stateMachine.SwitchState(jumpState);
    }

    public void SwitchToDash()
{
    if(sensor.isHeadBlocked)
        return;

    stateMachine.SwitchState(dashState);
}
    public void SwitchToSlide() {
         Debug.Log("<color=red>SwitchToSlide()</color>");
         stateMachine.SwitchState(slideState); }
    
    public void TryDash() { SwitchToDash(); }

   public void TrySlide()
    {
        if(sensor.isHeadBlocked)
            return;


        if(
            sensor.isGrounded &&
            !state.isDashing &&
            motionData.currentSpeed > 0.1f
        )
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
      
        stateMachine.SwitchState(crouchState);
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


public void SwitchToMomentumBurst(Vector3 dir)
{
    
    momentumBurstState.SetDirection(dir);
    
    stateMachine.SwitchState(momentumBurstState);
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

