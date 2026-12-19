// 功能：断裂绳的定长弧线摆荡与角度增益。
// 使用位置：由 RopeStateMachine 创建并派发，无需挂载。
// 负责：速度继承、重力积分、定长约束、切向转向、实际夹角计算、运动输出及释放动量交接。
// 本轮重力积分交由 PlayerMotor，断裂绳只使用派发的增量。
// 不负责：断裂或松手判断、状态切换、生命周期调度、最终移动、镜头、HUD 或其他绳索运动。
using UnityEngine;

// public sealed class RopeBreakState : IRopeState
public sealed class RopeBreakState : IRopeState, IRopeGravityState
{
    private readonly RopeController rope;
    private readonly PlayerController player;
    private readonly PlayerMotionData motion;
    private readonly RopeData config;
    private bool previousUseGravity;
    private Vector3 initialRadial;
    private float naturalLength;

    internal bool CanBreak => config.canBreak;
    internal float BreakAngle => config.breakAngle;
    internal float CurrentAngle => Vector3.Angle(initialRadial,
        (player.transform.position - rope.grapplePoint).normalized);

    public RopeBreakState(RopeController rope)
    {
        this.rope = rope;
        player = rope.player;
        motion = player.motionData;
        config = rope.currentRope;
    }

    private Vector3 pendingGravityDelta;

    public GravityProfile GetGravityProfile()
    {
        float phase = RopeGravityPhase.Swing(player.transform.position, rope.grapplePoint);
        return RopeGravityCurve.Evaluate(config, phase);
    }

    public void SetGravityDelta(Vector3 delta)
    {
        pendingGravityDelta = delta;
    }

    public void Enter()
    {
        player.state.ropeOverrideMovement = true;
        previousUseGravity = motion.useGravity;
        motion.useGravity = false;

        Vector3 offset = player.transform.position - rope.grapplePoint;
        initialRadial = offset.normalized;
        naturalLength = offset.magnitude;
        rope.ropeLength = naturalLength;

        Vector3 inherited = motion.moveVelocity + motion.gravityVelocity +
            motion.momentumVelocity + motion.externalVelocity;
        if (inherited.sqrMagnitude < 0.01f)
            inherited = motion.finalVelocity;
        if (inherited.sqrMagnitude < 0.01f)
            inherited = motion.currentVelocity;

        float minimum = config.minimumForwardSpeed;
        if (rope.ConsumeChain())
            minimum *= config.chainEnterBoostMultiplier;

        // 原弱弹性摆荡保留入绳径向速度，暂存供对照。
        // Vector3 forward = Vector3.ProjectOnPlane(player.transform.forward, initialRadial).normalized;
        // float deficit = Mathf.Max(0f, minimum - Vector3.Dot(inherited, forward));
        // rope.swingVelocity = inherited + forward * deficit;
        // motion.moveVelocity = rope.swingVelocity;
        Vector3 tangent = Vector3.ProjectOnPlane(inherited, initialRadial);
        Vector3 forward = Vector3.ProjectOnPlane(player.transform.forward, initialRadial);
        if (forward.sqrMagnitude > 0.0001f)
        {
            forward.Normalize();
            float deficit = Mathf.Max(0f, minimum - Vector3.Dot(tangent, forward));
            tangent += forward * deficit;
        }
        rope.swingVelocity = tangent;
        // 入绳帧由状态机立即派发 Update，统一输出定长位移。
        motion.moveVelocity = Vector3.zero;
        motion.gravityVelocity = Vector3.zero;
        motion.momentumVelocity = Vector3.zero;
        motion.externalVelocity = Vector3.zero;
    }

    public void Update()
    {
        Vector3 gravityDelta = pendingGravityDelta;
        pendingGravityDelta = Vector3.zero;
        float dt = Time.deltaTime;
        if (dt <= 0f)
        {
            motion.moveVelocity = Vector3.zero;
            return;
        }
        Vector3 offset = player.transform.position - rope.grapplePoint;
        Vector3 radial = offset.normalized;
        // 暂停径向弹性牵引，保留配置，等待确定伸缩方式。
        // float stretch = Mathf.Max(0f, offset.magnitude - naturalLength);
        // Vector3 elastic = -config.elasticity * stretch * radial;
        // Vector3 gravity = Vector3.up * player.moveConfig.gravity * config.gravityScale;
        // Vector3 velocity = rope.swingVelocity + (gravity + elastic) * dt;
        // Vector3 velocity = Vector3.ProjectOnPlane(rope.swingVelocity + gravity * dt, radial);
        Vector3 velocity = Vector3.ProjectOnPlane(rope.swingVelocity + gravityDelta, radial);
        velocity *= Mathf.Pow(config.totalVelocityRetain, dt);

        /* 原弱弹性运动输出，暂存供对照。
        // 转向仅旋转切向分量，径向伸缩速度原样保留。
        Vector3 radialVelocity = radial * Vector3.Dot(velocity, radial);
        rope.swingVelocity = radialVelocity + TurnTangent(velocity - radialVelocity, radial, dt);
        motion.moveVelocity = rope.swingVelocity;
        */
        Vector3 tangent = TurnTangent(velocity, radial, dt);
        Vector3 nextRadial = (offset + tangent * dt).normalized;
        Vector3 constrained = nextRadial * naturalLength;

        // 定长修正只进入本帧位移，释放和下一帧继承落点切平面上的速度。
        motion.moveVelocity = (constrained - offset) / dt;
        rope.swingVelocity = Vector3.ProjectOnPlane(tangent, nextRadial);
        motion.gravityVelocity = Vector3.zero;
        motion.momentumVelocity = Vector3.zero;
        motion.externalVelocity = Vector3.zero;
    }

    private Vector3 TurnTangent(Vector3 tangent, Vector3 radial, float dt)
    {
        Transform view = player.MainCamera.transform;
        Vector3 right = Vector3.ProjectOnPlane(view.right, Vector3.up).normalized;
        Vector3 target = view.forward + right * (player.inputData.moveInput.x * config.swingControl);
        target = Vector3.ProjectOnPlane(target, radial);
        if (radial == Vector3.zero || tangent == Vector3.zero || target == Vector3.zero)
            return tangent;

        float angle = Vector3.SignedAngle(tangent, target, radial);
        float limit = config.steeringTurnRate * dt;
        return Quaternion.AngleAxis(Mathf.Clamp(angle, -limit, limit), radial) * tangent;
    }

    internal void ReleaseMomentum(float actualAngle)
    {
        float multiplier = config.breakSpeedMultiplierCurve.Evaluate(actualAngle);
        motion.moveVelocity = Vector3.zero;
        motion.momentumVelocity = rope.swingVelocity * multiplier;
        rope.isSwinging = false;
        rope.RecordSwingRelease();
    }

    public void Exit()
    {
        pendingGravityDelta = Vector3.zero;
        motion.moveVelocity = Vector3.zero;
        player.state.ropeOverrideMovement = false;
        motion.useGravity = previousUseGravity;
    }
}
