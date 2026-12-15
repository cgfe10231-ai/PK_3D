using UnityEngine;

public class RopeController
{
    public PlayerController player;
    public RopeStateMachine stateMachine;

    public RopeData currentRope;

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

        stateMachine = new RopeStateMachine(this);
        stateMachine.SwitchState(new RopeIdleState(this));
    }

    public void Update()
    {
        ExpireChain();
        stateMachine.Update();
    }

    internal void RecordSwingRelease()
    {
        lastReleaseTime = Time.time;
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
            Time.time - lastReleaseTime > currentRope.chainReconnectWindow)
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