// 功能：断裂绳的弱弹性惯性摆荡与角度增益。
// 使用位置：由 RopeStateMachine 创建并派发，无需挂载。
// 负责：速度继承、弹性重力积分、切向转向、实际夹角计算、运动输出及释放动量交接。
// 不负责：断裂或松手判断、状态切换、生命周期调度、最终移动、镜头、HUD 或其他绳索运动。
using UnityEngine;

public sealed class RopeBreakState : IRopeState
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

        Vector3 forward = Vector3.ProjectOnPlane(player.transform.forward, initialRadial).normalized;
        float deficit = Mathf.Max(0f, minimum - Vector3.Dot(inherited, forward));
        rope.swingVelocity = inherited + forward * deficit;
        motion.moveVelocity = rope.swingVelocity;
        motion.gravityVelocity = Vector3.zero;
        motion.momentumVelocity = Vector3.zero;
        motion.externalVelocity = Vector3.zero;
    }

    public void Update()
    {
        float dt = Time.deltaTime;
        Vector3 offset = player.transform.position - rope.grapplePoint;
        Vector3 radial = offset.normalized;
        float stretch = Mathf.Max(0f, offset.magnitude - naturalLength);
        Vector3 elastic = -config.elasticity * stretch * radial;
        Vector3 gravity = Vector3.up * player.moveConfig.gravity * config.gravityScale;
        Vector3 velocity = rope.swingVelocity + (gravity + elastic) * dt;
        velocity *= Mathf.Pow(config.totalVelocityRetain, dt);

        // 转向仅旋转切向分量，径向伸缩速度原样保留。
        Vector3 radialVelocity = radial * Vector3.Dot(velocity, radial);
        rope.swingVelocity = radialVelocity + TurnTangent(velocity - radialVelocity, radial, dt);
        motion.moveVelocity = rope.swingVelocity;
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
        motion.moveVelocity = Vector3.zero;
        player.state.ropeOverrideMovement = false;
        motion.useGravity = previousUseGravity;
    }
}
