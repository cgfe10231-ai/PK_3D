using UnityEngine;

public class RopeController
{
    public PlayerController player;
    public RopeStateMachine stateMachine;

    public RopeData currentRope;
    private readonly RopeData basicRope;
    private readonly RopeData steeringRope;
    private readonly RopeData launchRope;
    private readonly RopeData shortRope;
    private readonly RopeData breakRope;
    private float releaseChainWindow;

    public RopePoint currentPoint;
    public Vector3 grapplePoint;
    public Vector3 swingVelocity;

    public float ropeLength;
    public bool isSwinging;
    // ===== 输入信号 =====
    public bool swingRequest;

    private float lastReleaseTime;
    private RopePoint lastReleasedPoint;
    private bool chainAvailable;

    public RopeController(PlayerController player)
    {
        this.player = player;
        currentRope = player.currentRope;
        basicRope = player.currentRope;
        steeringRope = player.steeringRope;
        launchRope = player.launchRope;
        shortRope = player.shortRope;
        breakRope = player.breakRope;

        stateMachine = new RopeStateMachine(this);
        stateMachine.SwitchState(new RopeIdleState(this));
    }

    internal void SelectRope(RopeType type)
    {
        // RopeData selected = type == RopeType.Steering ? steeringRope : basicRope;
        // RopeData selected = type == RopeType.Launch ? launchRope :
        // RopeData selected = type == RopeType.Short ? shortRope :
        RopeData selected = type == RopeType.Break ? breakRope :
            type == RopeType.Short ? shortRope :
            type == RopeType.Launch ? launchRope :
            type == RopeType.Steering ? steeringRope : basicRope;
        if (selected && selected.ropeType == type)
            currentRope = selected;
    }

    public void Update()
    {
        ExpireChain();
        stateMachine.Update();
    }

    internal void RecordSwingRelease()
    {
        lastReleaseTime = Time.time;
        // 切换配置不改变上一次释放已经获得的补速窗口。
        releaseChainWindow = currentRope ? currentRope.chainReconnectWindow : 0f;
        lastReleasedPoint = currentPoint;
        chainAvailable = true;
        ExpireChain();
    }

    private void ExpireChain()
    {
        if (!chainAvailable)
            return;

        IPlayerState state = player.GetCurrentState();
        if (!lastReleasedPoint || !currentRope || player.sensor.isGrounded ||
            !(state is RunState || state is JumpState) ||
            // Time.time - lastReleaseTime > currentRope.chainReconnectWindow)
            Time.time - lastReleaseTime > releaseChainWindow)
            chainAvailable = false;
    }

    internal bool ConsumeChain()
    {
        ExpireChain();
        bool connected = chainAvailable && currentPoint && currentPoint != lastReleasedPoint;
        chainAvailable = false;
        return connected;
    }

    public void RequestSwing()
    {
        swingRequest = true;
    }

    public void ConsumeSwingRequest()
    {
        swingRequest = false;
    }
}