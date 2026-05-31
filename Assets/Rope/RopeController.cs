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

    public RopeController(PlayerController player)
    {
        this.player = player;
        currentRope = player.currentRope;

        stateMachine = new RopeStateMachine(this);
        stateMachine.SwitchState(new RopeIdleState(this));
    }

    public void Update()
    {
        stateMachine.Update();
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