using UnityEngine;

// public class RopeSwingState : IRopeState
public class RopeSwingState : IRopeState, IRopeGravityState
{
    private const float MinimumForwardSpeed = 10f;
    private const float GravityScale = 1f;
    private const float MinLengthPadding = 0.1f;

    private readonly RopeController rope;
    private readonly PlayerMotor motor;

    private RopeData config;
    private bool descending;
    private bool previousUseGravity;

    public RopeSwingState(RopeController rope)
    {
        this.rope = rope;
        motor = rope.player.GetComponent<PlayerMotor>();
    }

    private Vector3 pendingGravityDelta;

    public GravityProfile GetGravityProfile()
    {
        float phase = RopeGravityPhase.Swing(rope.player.transform.position, rope.grapplePoint);
        if (RopeRuntimeTrace.Active)
            RopeRuntimeTrace.Line("Swing.Curve", $"phase={phase:G9} curveValue={config.gravityPhaseCurve.Evaluate(phase):G9} gravityScale={config.gravityScale:G9}");
        return RopeGravityCurve.Evaluate(config, phase);
    }

    public void SetGravityDelta(Vector3 delta)
    {
        pendingGravityDelta = delta;
    }

    public void Enter()
    {
        rope.player.state.ropeOverrideMovement = true;

        previousUseGravity = rope.player.motionData.useGravity;
        rope.player.motionData.useGravity = false;

        config = rope.currentRope;

        rope.ropeLength = Vector3.Distance(
            rope.player.transform.position,
            rope.grapplePoint);

        rope.ropeLength = Mathf.Max(rope.ropeLength, rope.player.controller.radius + GetMinLengthPadding());

        Vector3 ropeDir = GetRopeDirection();
        Vector3 inheritedVelocity = GetInheritedVelocity();
        if (RopeRuntimeTrace.Active)
            RopeRuntimeTrace.Line("Swing.Inherited", $"velocity={inheritedVelocity:G9}");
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
        descending = tangentVelocity.y < 0f;
        ClearMotorVelocities();

        Debug.Log(
            $"<color=#55DDFF><b>[RopeSwing Enter]</b></color> length=<color=#FFFF00>{rope.ropeLength:F2}</color> inherited=<color=#FFFF00>{inheritedVelocity}</color> tangent=<color=#33FF77>{rope.swingVelocity}</color>" +
            $" chain=<color=#55DDFF>{chained}</color> target=<color=#FFFF00>{minimumForwardSpeed:F3}</color> speedAfter=<color=#33FF77>{rope.swingVelocity.magnitude:F3}</color>"
        );
    }

    public void Update()
    {
        Vector3 gravityDelta = pendingGravityDelta;
        pendingGravityDelta = Vector3.zero;
        // Swing();
        Swing(gravityDelta);
        ClearMotorVelocities();

        // 松手判断移至 RopeStateMachine，在本帧摆荡结束后执行。
        // if (Input.GetKeyUp(KeyCode.R))
        // {
        //     ExitSwing();
        // }
    }

    public void Exit()
    {
        pendingGravityDelta = Vector3.zero;
        descending = false;
        rope.player.state.ropeOverrideMovement = false;
        rope.player.motionData.useGravity = previousUseGravity;

        Debug.Log("<color=#55DDFF><b>[RopeSwing Exit]</b></color>");
    }

    // private void Swing()
    private void Swing(Vector3 gravityDelta)
    {
        Vector3 ropeDir = GetRopeDirection();

        /* 原独立重力积分，保留供对照。
        rope.swingVelocity +=
            Vector3.up *
            rope.player.moveConfig.gravity *
            GetGravityScale() *
            Time.deltaTime;
        */
        RopeRuntimeTrace.Swing(rope, config, ropeDir, gravityDelta);
        rope.swingVelocity += gravityDelta;
        RopeRuntimeTrace.Node("Swing.AfterGravity", rope);

        rope.swingVelocity = Vector3.ProjectOnPlane(rope.swingVelocity, ropeDir);

        RopeRuntimeTrace.Node("Swing.AfterProjection", rope);
        Vector3 before = rope.player.transform.position;
        Vector3 tangent = rope.swingVelocity;
        // CollisionFlags contacts = rope.player.controller.Move(tangent * Time.deltaTime);
        CollisionFlags contacts = motor.ExecuteDisplacement(tangent * Time.deltaTime);
        RopeRuntimeTrace.Node("Swing.AfterMove", rope, contacts);
        Vector3 traceBeforeCorrection = rope.player.transform.position;
        contacts |= EnforceFixedLength();

        if (RopeRuntimeTrace.Active)
            RopeRuntimeTrace.Line("Swing.CorrectionResult", $"actualCorrection={rope.player.transform.position - traceBeforeCorrection:G9} combinedFlags={contacts} descendingBefore={descending}");
        // if (PassedLowestPoint(before, tangent, contacts))
        bool tracePassed = PassedLowestPoint(before, tangent, contacts);
        if (tracePassed)
            ApplyLowestPointLoss();
        if (RopeRuntimeTrace.Active)
            RopeRuntimeTrace.Line("Swing.AfterLowestPoint", $"passed={tracePassed} descending={descending} retain={config.basicLowestPointVelocityRetain:G9} velocity={rope.swingVelocity:G9} flags={contacts}");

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

    private bool PassedLowestPoint(Vector3 before, Vector3 tangent, CollisionFlags contacts)
    {
        // 碰撞或约束修正受阻时，不沿用碰撞前的下降记录。
        if (contacts != CollisionFlags.None)
        {
            descending = false;
            return false;
        }

        Vector3 displacement = rope.player.transform.position - before;
        if (Vector3.Dot(displacement, tangent) <= 0f)
            return false;

        // 实际下降后保留记录，竖直速度恰好为零时等待后续上升。
        if (displacement.y < 0f && tangent.y < 0f && rope.swingVelocity.y <= 0f)
            descending = true;

        if (!descending || rope.swingVelocity.y <= 0f)
            return false;

        descending = false;
        return true;
    }

    private void ApplyLowestPointLoss()
    {
        if (config != null)
            rope.swingVelocity *= config.basicLowestPointVelocityRetain;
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

    private CollisionFlags EnforceFixedLength()
    {
        Vector3 offset = rope.player.transform.position - rope.grapplePoint;
        float distance = offset.magnitude;

        if (distance <= 0.0001f)
        {
            RopeRuntimeTrace.Node("Swing.CorrectionAndReprojectionSkipped", rope);
            return CollisionFlags.None;
        }

        Vector3 constrainedPosition = rope.grapplePoint + offset.normalized * rope.ropeLength;
        Vector3 correction = constrainedPosition - rope.player.transform.position;

        CollisionFlags contacts = CollisionFlags.None;
        if (correction.sqrMagnitude > 0.000001f)
        {
            // contacts = rope.player.controller.Move(correction);
            contacts = motor.ExecuteDisplacement(correction);
        }

        RopeRuntimeTrace.Node("Swing.AfterCorrection", rope, contacts);
        Vector3 ropeDir = GetRopeDirection();
        rope.swingVelocity = Vector3.ProjectOnPlane(rope.swingVelocity, ropeDir);
        RopeRuntimeTrace.Node("Swing.AfterReprojection", rope, contacts);
        if (RopeRuntimeTrace.Active)
            RopeRuntimeTrace.Line("Swing.Constraint", $"requestedCorrection={correction:G9} correctedRadial={ropeDir:G9}");
        return contacts;
    }

    private void ClearMotorVelocities()
    {
        rope.player.motionData.moveVelocity = Vector3.zero;
        rope.player.motionData.gravityVelocity = Vector3.zero;
        rope.player.motionData.momentumVelocity = Vector3.zero;
        rope.player.motionData.externalVelocity = Vector3.zero;
    }

    // private void ExitSwing()
    internal void ReleaseMomentum()
    {
        RopeRuntimeTrace.Stack("Basic.ReleaseMomentum.Stack");
        rope.player.motionData.momentumVelocity = rope.swingVelocity;
        rope.isSwinging = false;
        rope.RecordSwingRelease();

        Debug.Log(
            $"<color=#55DDFF><b>[RopeSwing Release]</b></color> inherited momentum=<color=#33FF77>{rope.swingVelocity}</color>"
        );

        // rope.stateMachine.SwitchState(new RopeIdleState(rope));
    }
}
