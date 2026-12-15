using UnityEngine;

public class RopeSwingState : IRopeState
{
    private const float DefaultAutoReleaseTime = 0.8f;
    private const float TotalVelocityRetain = 0.6f;
    private const float MinimumForwardSpeed = 10f;
    private const float GravityScale = 1f;
    private const float MinLengthPadding = 0.1f;

    private readonly RopeController rope;

    private RopeData config;
    private float swingTimer;
    private float autoReleaseTime = DefaultAutoReleaseTime;
    private bool previousUseGravity;

    public RopeSwingState(RopeController rope)
    {
        this.rope = rope;
    }

    public void Enter()
    {
        rope.player.state.ropeOverrideMovement = true;

        previousUseGravity = rope.player.motionData.useGravity;
        rope.player.motionData.useGravity = false;

        config = rope.currentRope;
        swingTimer = 0f;
        autoReleaseTime = Mathf.Max(0.01f, GetAutoReleaseTime());

        rope.ropeLength = Vector3.Distance(
            rope.player.transform.position,
            rope.grapplePoint);

        rope.ropeLength = Mathf.Max(rope.ropeLength, rope.player.controller.radius + GetMinLengthPadding());

        Vector3 ropeDir = GetRopeDirection();
        Vector3 inheritedVelocity = GetInheritedVelocity();
        Vector3 tangentVelocity = Vector3.ProjectOnPlane(inheritedVelocity, ropeDir);

        Vector3 forwardTangent = Vector3.ProjectOnPlane(
            rope.player.transform.forward,
            ropeDir);

        bool chained = rope.ConsumeChain();
        float minimumForwardSpeed = GetMinimumForwardSpeed();
        if (chained)
            minimumForwardSpeed *= config.chainEnterBoostMultiplier;

        if (forwardTangent.sqrMagnitude > 0.0001f)
        {
            forwardTangent.Normalize();

            float forwardSpeed = Vector3.Dot(tangentVelocity, forwardTangent);
            // float minimumForwardSpeed = GetMinimumForwardSpeed();
            if (forwardSpeed < minimumForwardSpeed)
            {
                tangentVelocity += forwardTangent * (minimumForwardSpeed - forwardSpeed);
            }
        }

        rope.swingVelocity = tangentVelocity;
        ClearMotorVelocities();

        Debug.Log(
            $"<color=#55DDFF><b>[RopeSwing Enter]</b></color> length=<color=#FFFF00>{rope.ropeLength:F2}</color> inherited=<color=#FFFF00>{inheritedVelocity}</color> tangent=<color=#33FF77>{rope.swingVelocity}</color>" +
            $" chain=<color=#55DDFF>{chained}</color> target=<color=#FFFF00>{minimumForwardSpeed:F3}</color> speedAfter=<color=#33FF77>{rope.swingVelocity.magnitude:F3}</color>"
        );
    }

    public void Update()
    {
        swingTimer += Time.deltaTime;

        Swing();
        ClearMotorVelocities();

        if (swingTimer >= autoReleaseTime || Input.GetKeyUp(KeyCode.R))
        {
            ExitSwing();
        }
    }

    public void Exit()
    {
        rope.player.state.ropeOverrideMovement = false;
        rope.player.motionData.useGravity = previousUseGravity;

        Debug.Log("<color=#55DDFF><b>[RopeSwing Exit]</b></color>");
    }

    private void Swing()
    {
        Vector3 ropeDir = GetRopeDirection();

        rope.swingVelocity +=
            Vector3.up *
            rope.player.moveConfig.gravity *
            GetGravityScale() *
            Time.deltaTime;

        rope.swingVelocity = Vector3.ProjectOnPlane(rope.swingVelocity, ropeDir);

        float retain = Mathf.Clamp01(GetTotalVelocityRetain());
        float frameDamping = Mathf.Pow(retain, Time.deltaTime / autoReleaseTime);
        rope.swingVelocity *= frameDamping;

        rope.player.controller.Move(rope.swingVelocity * Time.deltaTime);

        EnforceFixedLength();

        Debug.DrawLine(rope.grapplePoint, rope.player.transform.position, Color.red);
        Debug.DrawRay(rope.player.transform.position, rope.swingVelocity, Color.green);
    }

    private Vector3 GetRopeDirection()
    {
        Vector3 offset = rope.player.transform.position - rope.grapplePoint;

        if (offset.sqrMagnitude < 0.0001f)
        {
            return -rope.player.transform.forward;
        }

        return offset.normalized;
    }

    private Vector3 GetInheritedVelocity()
    {
        PlayerMotionData motion = rope.player.motionData;

        Vector3 inherited =
            motion.moveVelocity +
            motion.gravityVelocity +
            motion.momentumVelocity +
            motion.externalVelocity;

        if (inherited.sqrMagnitude < 0.01f)
        {
            inherited = motion.finalVelocity;
        }

        if (inherited.sqrMagnitude < 0.01f)
        {
            inherited = motion.currentVelocity;
        }

        return inherited;
    }

    private float GetAutoReleaseTime()
    {
        return config != null ? config.autoReleaseTime : DefaultAutoReleaseTime;
    }

    private float GetTotalVelocityRetain()
    {
        return config != null ? config.totalVelocityRetain : TotalVelocityRetain;
    }

    private float GetMinimumForwardSpeed()
    {
        return config != null ? config.minimumForwardSpeed : MinimumForwardSpeed;
    }

    private float GetGravityScale()
    {
        return config != null ? config.gravityScale : GravityScale;
    }

    private float GetMinLengthPadding()
    {
        return config != null ? config.minLengthPadding : MinLengthPadding;
    }

    private void EnforceFixedLength()
    {
        Vector3 offset = rope.player.transform.position - rope.grapplePoint;
        float distance = offset.magnitude;

        if (distance <= 0.0001f)
        {
            return;
        }

        Vector3 constrainedPosition = rope.grapplePoint + offset.normalized * rope.ropeLength;
        Vector3 correction = constrainedPosition - rope.player.transform.position;

        if (correction.sqrMagnitude > 0.000001f)
        {
            rope.player.controller.Move(correction);
        }

        Vector3 ropeDir = GetRopeDirection();
        rope.swingVelocity = Vector3.ProjectOnPlane(rope.swingVelocity, ropeDir);
    }

    private void ClearMotorVelocities()
    {
        rope.player.motionData.moveVelocity = Vector3.zero;
        rope.player.motionData.gravityVelocity = Vector3.zero;
        rope.player.motionData.momentumVelocity = Vector3.zero;
        rope.player.motionData.externalVelocity = Vector3.zero;
    }

    private void ExitSwing()
    {
        rope.player.motionData.momentumVelocity = rope.swingVelocity;
        rope.isSwinging = false;
        rope.RecordSwingRelease();

        Debug.Log(
            $"<color=#55DDFF><b>[RopeSwing Release]</b></color> inherited momentum=<color=#33FF77>{rope.swingVelocity}</color>"
        );

        rope.stateMachine.SwitchState(new RopeIdleState(rope));
    }
}
