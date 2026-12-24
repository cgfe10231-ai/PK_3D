// 功能：转向绳的独立摆荡运动状态。
// 使用位置：由 RopeStateMachine 创建并派发，无需挂载。
// 负责：入绳继承与补速、切向重力及衰减、定长位移换算和释放动量交接。
// 不负责：切换和释放判断、方向算法、最终移动、碰撞处理或镜头表现。
using UnityEngine;

// public sealed class RopeSteeringState : IRopeState
public sealed class RopeSteeringState : IRopeState, IRopeGravityState
{
    private readonly RopeController rope;
    private readonly PlayerController player;
    private readonly PlayerMotionData motion;
    private RopeData config;
    private bool previousUseGravity;
    private bool horizontalSteering;
    private float verticalOffset;
    private RopeSteeringPendulum pendulum;
    private Vector3 steeringStartPosition;
    private Vector3 steeringStartVelocity;
    internal bool IsHorizontalSteering => horizontalSteering;

    // internal float Elapsed { get; private set; }
    // internal float AutoReleaseTime { get; private set; }
    private RopeSteeringAngle turnAngle;
    internal float RemainingAngle => turnAngle.Remaining(config.steeringMaxAngle);

    public RopeSteeringState(RopeController rope)
    {
        this.rope = rope;
        player = rope.player;
        motion = player.motionData;
    }

    private Vector3 pendingGravityDelta;

    public GravityProfile GetGravityProfile()
    {
        if (horizontalSteering)
            return GravityProfile.Zero;

        float phase = RopeGravityPhase.Swing(player.transform.position, rope.grapplePoint);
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
        horizontalSteering = false;
        player.inputData.BeginRopeSteeringInput();
        player.state.ropeOverrideMovement = true;
        previousUseGravity = motion.useGravity;
        motion.useGravity = false;
        config = rope.currentRope;
        // Elapsed = 0f;
        // AutoReleaseTime = Mathf.Max(0.01f, config.steeringDuration);
        turnAngle = new RopeSteeringAngle();

        Vector3 offset = player.transform.position - rope.grapplePoint;
        rope.ropeLength = Mathf.Max(offset.magnitude, player.controller.radius + config.minLengthPadding);
        Vector3 radial = GetRadial(offset);
        Vector3 inherited = motion.moveVelocity + motion.gravityVelocity +
            motion.momentumVelocity + motion.externalVelocity;
        if (inherited.sqrMagnitude < 0.01f)
            inherited = motion.finalVelocity;
        if (inherited.sqrMagnitude < 0.01f)
            inherited = motion.currentVelocity;

        if (RopeRuntimeTrace.Active)
            RopeRuntimeTrace.Line("Swing.Inherited", $"velocity={inherited:G9}");
        Vector3 tangent = Vector3.ProjectOnPlane(inherited, radial);
        Vector3 forward = Vector3.ProjectOnPlane(player.transform.forward, radial);
        float minimum = config.minimumForwardSpeed;
        if (rope.ConsumeChain())
            minimum *= config.chainEnterBoostMultiplier;

        if (forward.sqrMagnitude > 0.0001f)
        {
            forward.Normalize();
            float deficit = minimum - Vector3.Dot(tangent, forward);
            if (deficit > 0f)
                tangent += forward * deficit;
        }

        rope.swingVelocity = tangent;
        pendulum = new RopeSteeringPendulum(rope, config);
        WriteMovement(Vector3.zero);
    }

    internal void TryBeginHorizontalSteering()
    {
        RopeRuntimeTrace.Stack("TryBeginHorizontalSteering.Stack");
        RopeRuntimeTrace.State("TryBeginHorizontalSteering.Before", rope);
        Vector3 velocity = rope.swingVelocity;
        Vector3 horizontal = new Vector3(velocity.x, 0f, velocity.z);
        float horizontalSpeed = horizontal.magnitude;
        // 纯竖直或静止时没有可继承的水平朝向，继续自然摆荡。
        if (horizontalSpeed == 0f)
        {
            RopeRuntimeTrace.State("TryBeginHorizontalSteering.NoHeading", rope);
            return;
        }

        steeringStartPosition = player.transform.position;
        steeringStartVelocity = velocity;
        verticalOffset = steeringStartPosition.y - rope.grapplePoint.y;


        // rope.swingVelocity = (horizontal / horizontalSpeed) * steeringStartVelocity.magnitude;
        rope.swingVelocity = steeringStartVelocity;


        horizontalSteering = true;
        RopeRuntimeTrace.Stack("Turn.Enter.Stack");
        if (RopeRuntimeTrace.Active)
            RopeRuntimeTrace.Line("Turn.Enter", $"position={steeringStartPosition:G9} swingVelocity={steeringStartVelocity:G9} lockedY={steeringStartPosition.y:G9} horizontalVelocity={rope.swingVelocity:G9} remaining={RemainingAngle:G9}");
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

        // Elapsed += dt;
        // 以上一次 Motor 移动后的实际位置为准，碰撞后也重新取径向。
        Vector3 offset = player.transform.position - rope.grapplePoint;


        if (horizontalSteering)
        {
            Vector3 velocity = rope.swingVelocity;

            Vector3 horizontal = new Vector3(
                velocity.x, 0f, velocity.z);

            // 转向半径由实际水平速率决定。
            Vector3 turned = GetTurnDirection(
                horizontal, horizontal.magnitude,
                dt, out float step);

            // 保留原有角度速度损耗。
            float retain = turnAngle.Accumulate(
                step,
                config.steeringMaxAngle,
                config.totalVelocityRetain);

            float totalSpeed = velocity.magnitude * retain;

            // 继承带符号的竖直速度。
            float startY = velocity.y * retain;

            float brake = Mathf.Max(
                0.01f, config.steeringVerticalBrake);

            // 竖直速度逐渐归零。
            float nextY = Mathf.MoveTowards(
                startY, 0f, brake * dt);

            // 计算本帧惯性过渡产生的竖直位移。
            if (velocity.y != 0f)
            {
                float brakeTime = Mathf.Min(
                    dt, Mathf.Abs(startY) / brake);

                float deltaY =
                    (startY + nextY) * 0.5f * brakeTime;

                verticalOffset = offset.y + deltaY;
            }

            // 竖直速率逐渐转移到水平速率，
            // 不额外增加总速率。
            float horizontalSpeed = Mathf.Sqrt(
                Mathf.Max(
                    0f,
                    totalSpeed * totalSpeed - nextY * nextY
                )
            );

            Vector3 nextVelocity =
                turned * horizontalSpeed
                + Vector3.up * nextY;

            WriteHorizontalMovement(
                nextVelocity, offset.y, dt);

            return;
        }


        RopeRuntimeTrace.Stack("Pendulum.Swing.Stack");
        pendulum.Swing(gravityDelta, dt);
        // 两次实际位移均由 Motor 执行，不再通过移动槽重复提交。
        WriteMovement(Vector3.zero);

        // Vector3 radial = GetRadial(offset);
        // Vector3 gravity = Vector3.up * player.moveConfig.gravity * config.gravityScale;
        // Vector3 tangent = Vector3.ProjectOnPlane(rope.swingVelocity + gravity * dt, radial);
        // Vector3 tangent = Vector3.ProjectOnPlane(rope.swingVelocity + gravityDelta, radial);
        // tangent *= Mathf.Pow(Mathf.Clamp01(config.totalVelocityRetain), dt / AutoReleaseTime);

        /* 原三维转向及定长计算，保留供对照。
        float speed = tangent.magnitude;
        if (speed > 0f)
        {
            // v / r 为弧度每秒，转成度每秒后再应用角速度上限。
            float radius = Mathf.Max(0.001f, config.steeringRadiusCurve.Evaluate(speed));
            float turnRate = Mathf.Min(speed / radius * Mathf.Rad2Deg, config.steeringTurnRate);
            float maxAngleDegrees = Mathf.Max(0f, turnRate) * dt;

            Transform camera = player.MainCamera.transform;
            Vector3 right = Vector3.ProjectOnPlane(camera.right, Vector3.up).normalized;
            Vector3 direction = RopeSteering.Turn(tangent / speed, radial, camera.forward,
                // right, player.inputData.moveInput.x, config, dt);
                right, player.inputData.moveInput.x, config.swingControl, maxAngleDegrees);
            tangent = direction * speed;
        }

        // 只把定长修正写入本帧移动槽，独立保留可交接的切向速度。
        rope.swingVelocity = tangent;
        Vector3 predicted = offset + tangent * dt;
        Vector3 constrained = predicted.sqrMagnitude > 0.00000001f
            ? predicted.normalized * rope.ropeLength
            : radial * rope.ropeLength;
        WriteMovement((constrained - offset) / dt);
        */

        /* 原方向差触发和预测位移，停用并保留历史注释。
        // 水平分量只提供朝向。首次转向使用自然摆荡的完整切向速率。
        float speed = tangent.magnitude;
        Vector3 horizontal = new Vector3(tangent.x, 0f, tangent.z);
        Vector3 heading = horizontal.normalized;
        // Vector3 direction = GetTurnDirection(horizontal, speed, dt);
        Vector3 direction = GetTurnDirection(horizontal, speed, dt, out float firstStep);
        // Turn 在无效输入时直接返回单位朝向，零旋转时还会再归一化一次。
        // 排除这两种未转向结果，不设置角度阈值。

        // 尚未转向时沿用自然摆荡的三维定长约束。
        rope.swingVelocity = tangent;
        Vector3 predicted = offset + tangent * dt;
        Vector3 natural = predicted.sqrMagnitude > 0.00000001f
            ? predicted.normalized * rope.ropeLength
            : radial * rope.ropeLength;
        WriteMovement((natural - offset) / dt);
        */
    }

    // private Vector3 GetTurnDirection(Vector3 horizontal, float speed, float dt)
    private Vector3 GetTurnDirection(Vector3 horizontal, float speed, float dt, out float step)
    {
        step = 0f;
        if (horizontal.sqrMagnitude == 0f)
            return Vector3.zero;

        float radius = Mathf.Max(0.001f, config.steeringRadiusCurve.Evaluate(speed));
        float turnRate = Mathf.Min(speed / radius * Mathf.Rad2Deg, config.steeringTurnRate);
        // float maxAngle = Mathf.Max(0f, turnRate) * dt;
        float maxAngle = Mathf.Min(Mathf.Max(0f, turnRate) * dt, RemainingAngle);
        Transform camera = player.MainCamera.transform;
        RopeRuntimeTrace.Target(camera, player.inputData.moveInput.x, config.swingControl, maxAngle);
        return RopeSteering.Turn(horizontal, camera.forward, camera.right,
            // player.inputData.moveInput.x, config.swingControl, maxAngle);
            player.inputData.moveInput.x, config.swingControl, maxAngle, out step);
    }

    private void WriteHorizontalMovement(
        Vector3 velocity,
        float currentOffsetY,
        float dt)
    {
        // 保留完整速度，用于惯性继承和脱绳交接。
        rope.swingVelocity = velocity;

        // 水平速度用于 ZX 平面运动。
        Vector3 horizontal = new Vector3(
            velocity.x, 0f, velocity.z);

        // 竖直位置由惯性过渡及最终高度约束控制。
        float correctionY = verticalOffset - currentOffsetY;

        WriteMovement(
            horizontal + Vector3.up * (correctionY / dt)
        );
    }

    private Vector3 GetRadial(Vector3 offset)
    {
        return offset.sqrMagnitude < 0.0001f ? -player.transform.forward : offset.normalized;
    }

    private void WriteMovement(Vector3 velocity)
    {
        motion.moveVelocity = velocity;
        motion.gravityVelocity = Vector3.zero;
        motion.momentumVelocity = Vector3.zero;
        motion.externalVelocity = Vector3.zero;
    }

    internal void ReleaseMomentum()
    {
        RopeRuntimeTrace.Stack("Steering.ReleaseMomentum.Stack");
        motion.moveVelocity = Vector3.zero;
        motion.momentumVelocity = rope.swingVelocity;
        rope.isSwinging = false;
        rope.RecordSwingRelease();
    }

    public void Exit()
    {
        RopeRuntimeTrace.Stack("Steering.Exit.Stack");
        pendingGravityDelta = Vector3.zero;
        motion.moveVelocity = Vector3.zero;
        player.state.ropeOverrideMovement = false;
        motion.useGravity = previousUseGravity;
        horizontalSteering = false;
        verticalOffset = 0f;
    }
}
