// 功能：短绳按住 R 时沿当前位置到锚点的直线牵引。
// 使用位置：由 RopeStateMachine 创建并派发，无需挂载。
// 负责：速度继承、弹性牵引、末帧位移截断、运动槽输出和释放动量交接。
// 不负责：输入采集、状态判断与切换、生命周期调度、最终移动、镜头、HUD 或其他绳索运动。
using UnityEngine;

// public sealed class RopeShortState : IRopeState
public sealed class RopeShortState : IRopeState, IRopeGravityState
{
    private readonly RopeController rope;
    private readonly PlayerController player;
    private readonly PlayerMotionData motion;
    private readonly RopeData config;
    private bool previousUseGravity;
    // private float targetLength;
    private float speed;
    private float startTime;

    internal float Elapsed => Time.time - startTime;
    internal float AutoReleaseTime => config.shortDuration;
    internal bool AtAnchor => player.transform.position == rope.grapplePoint;

    public RopeShortState(RopeController rope)
    {
        this.rope = rope;
        player = rope.player;
        motion = player.motionData;
        config = rope.currentRope;
    }

    private Vector3 pendingGravityDelta;
    private float initialDistance;

    public GravityProfile GetGravityProfile()
    {
        Vector3 offset = rope.grapplePoint - player.transform.position;
        float remaining = offset.magnitude;
        float phase = RopeGravityPhase.Pull(remaining, initialDistance);
        return RopeGravityCurve.Evaluate(config, phase);
    }

    public void SetGravityDelta(Vector3 delta)
    {
        pendingGravityDelta = delta;
    }

    public void Enter()
    {
        startTime = Time.time;
        initialDistance = Vector3.Distance(player.transform.position, rope.grapplePoint);
        // targetLength = config.ropeLength;
        player.state.ropeOverrideMovement = true;
        previousUseGravity = motion.useGravity;
        motion.useGravity = false;

        Vector3 inherited = motion.moveVelocity + motion.gravityVelocity +
            motion.momentumVelocity + motion.externalVelocity;
        if (inherited.sqrMagnitude < 0.01f)
            inherited = motion.finalVelocity;
        if (inherited.sqrMagnitude < 0.01f)
            inherited = motion.currentVelocity;

        // Vector3 radial = (player.transform.position - rope.grapplePoint).normalized;
        // Vector3 forward = Vector3.ProjectOnPlane(player.transform.forward, radial).normalized;
        float minimum = config.minimumForwardSpeed;
        if (rope.ConsumeChain())
            minimum *= config.chainEnterBoostMultiplier;

        /* 原摆荡入绳计算，保留供对照。
        // 只补足前向切向分量，保留原有侧向和向内惯性。
        float deficit = Mathf.Max(0f, minimum - Vector3.Dot(inherited, forward));
        rope.swingVelocity = inherited + forward * deficit;
        Update();
        */
        speed = Mathf.Max(inherited.magnitude, minimum);
        rope.swingVelocity = (rope.grapplePoint - player.transform.position).normalized * speed;
        WriteMovement(Vector3.zero);
    }

    public void Update()
    {
        Vector3 gravityDelta = pendingGravityDelta;
        pendingGravityDelta = Vector3.zero;
        float dt = Time.deltaTime;
        if (dt <= 0f)
        {
            WriteMovement(Vector3.zero);
            return;
        }

        Vector3 offset = rope.grapplePoint - player.transform.position;
        float remaining = offset.magnitude;
        Vector3 direction = offset.normalized;
        float acceleration = config.elasticity * remaining;
        speed += acceleration * dt;
        float deltaSpeed = Vector3.Dot(gravityDelta, direction);
        speed = Mathf.Max(0f, speed + deltaSpeed);

        // 仅限制交给 Motor 的位移，释放时仍使用最后有效方向和完整牵引速率。
        rope.swingVelocity = direction * speed;
        float displacement = Mathf.Min(speed * dt, remaining);
        WriteMovement(direction * (displacement / dt));
    }

    /* 原收绳、惯性摆荡及切向转向，暂时停用。
        Vector3 offset = player.transform.position - rope.grapplePoint;
        float distance = offset.magnitude;
        Vector3 radial = offset.normalized;
        float stretch = Mathf.Max(0f, distance - targetLength);
        rope.ropeLength = Mathf.Max(targetLength, distance - config.shortReelSpeed * dt);

        Vector3 velocity = rope.swingVelocity + Vector3.up * (player.moveConfig.gravity * config.gravityScale * dt);
        velocity -= radial * (config.elasticity * stretch * dt);
        float radialSpeed = Vector3.Dot(velocity, radial);
        Vector3 tangent = velocity - radial * radialSpeed;
        tangent = TurnTangent(tangent, radial, dt);

        // 绳索收紧时跟随收绳速度，已有更快的向内速度继续保留。
        if (stretch > 0f)
            radialSpeed = Mathf.Min(radialSpeed, (rope.ropeLength - distance) / dt);

        velocity = tangent + radial * radialSpeed;
        Vector3 next = offset + velocity * dt;
        if (next.magnitude >= rope.ropeLength)
        {
            // 只限制越界，松弛时不向外拉。位置修正不加入释放速度。
            Vector3 normal = next.normalized;
            next = normal * rope.ropeLength;
            velocity -= normal * Mathf.Max(0f, Vector3.Dot(velocity, normal));
        }

        rope.swingVelocity = velocity;
        WriteMovement((next - offset) / dt);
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
    */

    private void WriteMovement(Vector3 velocity)
    {
        motion.moveVelocity = velocity;
        motion.gravityVelocity = Vector3.zero;
        motion.momentumVelocity = Vector3.zero;
        motion.externalVelocity = Vector3.zero;
    }

    internal void ReleaseMomentum()
    {
        motion.moveVelocity = Vector3.zero;
        motion.momentumVelocity = rope.swingVelocity * config.totalVelocityRetain;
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
