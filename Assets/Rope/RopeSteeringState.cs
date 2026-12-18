// 功能：转向绳的独立摆荡运动状态。
// 使用位置：由 RopeStateMachine 创建并派发，无需挂载。
// 负责：入绳继承与补速、切向重力及衰减、定长位移换算和释放动量交接。
// 不负责：切换和释放判断、方向算法、最终移动、碰撞处理或镜头表现。
using UnityEngine;

public sealed class RopeSteeringState : IRopeState
{
    private readonly RopeController rope;
    private readonly PlayerController player;
    private readonly PlayerMotionData motion;
    private RopeData config;
    private bool previousUseGravity;

    internal float Elapsed { get; private set; }
    internal float AutoReleaseTime { get; private set; }

    public RopeSteeringState(RopeController rope)
    {
        this.rope = rope;
        player = rope.player;
        motion = player.motionData;
    }

    public void Enter()
    {
        player.state.ropeOverrideMovement = true;
        previousUseGravity = motion.useGravity;
        motion.useGravity = false;
        config = rope.currentRope;
        Elapsed = 0f;
        AutoReleaseTime = Mathf.Max(0.01f, config.autoReleaseTime);

        Vector3 offset = player.transform.position - rope.grapplePoint;
        rope.ropeLength = Mathf.Max(offset.magnitude, player.controller.radius + config.minLengthPadding);
        Vector3 radial = GetRadial(offset);
        Vector3 inherited = motion.moveVelocity + motion.gravityVelocity +
            motion.momentumVelocity + motion.externalVelocity;
        if (inherited.sqrMagnitude < 0.01f)
            inherited = motion.finalVelocity;
        if (inherited.sqrMagnitude < 0.01f)
            inherited = motion.currentVelocity;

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
        WriteMovement(Vector3.zero);
    }

    public void Update()
    {
        float dt = Time.deltaTime;
        if (dt <= 0f)
        {
            WriteMovement(Vector3.zero);
            return;
        }

        Elapsed += dt;
        // 以上一次 Motor 移动后的实际位置为准，碰撞后也重新取径向。
        Vector3 offset = player.transform.position - rope.grapplePoint;
        Vector3 radial = GetRadial(offset);
        Vector3 gravity = Vector3.up * player.moveConfig.gravity * config.gravityScale;
        Vector3 tangent = Vector3.ProjectOnPlane(rope.swingVelocity + gravity * dt, radial);
        tangent *= Mathf.Pow(Mathf.Clamp01(config.totalVelocityRetain), dt / AutoReleaseTime);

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

        // 先完整求出无转向时的定长落点。此后只在该高度的水平圆上选点。
        Vector3 predicted = offset + tangent * dt;
        Vector3 natural = predicted.sqrMagnitude > 0.00000001f
            ? predicted.normalized * rope.ropeLength
            : radial * rope.ropeLength;
        Vector3 constrained = natural;
        rope.swingVelocity = tangent;

        Vector3 horizontal = new Vector3(tangent.x, 0f, tangent.z);
        float speed = horizontal.magnitude;
        if (speed > 0.00001f)
        {
            float radius = Mathf.Max(0.001f, config.steeringRadiusCurve.Evaluate(speed));
            float turnRate = Mathf.Min(speed / radius * Mathf.Rad2Deg, config.steeringTurnRate);
            float maxAngle = Mathf.Max(0f, turnRate) * dt;
            Transform camera = player.MainCamera.transform;
            Vector3 heading = horizontal / speed;
            Vector3 direction = RopeSteering.Turn(heading, camera.forward, camera.right,
                player.inputData.moveInput.x, config.swingControl, maxAngle);
            if (direction == heading)
            {
                WriteMovement((natural - offset) / dt);
                return;
            }

            Vector3 start = new Vector3(offset.x, 0f, offset.z);
            Vector3 end = new Vector3(natural.x, 0f, natural.z);
            if (start.sqrMagnitude == 0f)
            {
                // 锚点正下方或正上方，等高圆上所有方向的位移预算相同。
                constrained = direction * end.magnitude + Vector3.up * natural.y;
                rope.swingVelocity = direction * speed + Vector3.up * tangent.y;
            }
            else
            {
                // 保持 Y 速度和切向约束，水平径向分量也就确定了。
                // 只允许改变绕锚点的侧向分量，且不能放大其绝对值。
                Vector3 outward = start / start.magnitude;
                Vector3 side = Vector3.Cross(Vector3.up, outward);
                float along = Vector3.Dot(horizontal, outward);
                float lateral = Vector3.Dot(horizontal, side);
                float aimAlong = Vector3.Dot(direction, outward);
                if (along * aimAlong > 0f && Mathf.Abs(lateral) > 0.00001f)
                {
                    float desired = along * Vector3.Dot(direction, side) / aimAlong;
                    float bound = Mathf.Abs(lateral);
                    float accepted = Mathf.Clamp(desired, -bound, bound);

                    // 同一高度的圆半径取自自然落点。沿水平径向补足圆周约束，
                    // 修正量只进位移槽，不传入释放动量。
                    float x = Vector3.Dot(end, outward);
                    float z = Vector3.Dot(end, side);
                    Vector3 budget = end - start;
                    for (int i = 0; i < 8 && accepted != lateral; i++)
                    {
                        float newZ = z * (accepted / lateral);
                        float newX = Mathf.Sign(x) * Mathf.Sqrt(Mathf.Max(0f, end.sqrMagnitude - newZ * newZ));
                        Vector3 candidate = outward * newX + side * newZ;
                        Vector3 delta = candidate - start;
                        if (delta.sqrMagnitude <= budget.sqrMagnitude &&
                            Vector3.Angle(budget, delta) <= maxAngle)
                        {
                            constrained = candidate + Vector3.up * natural.y;
                            rope.swingVelocity = tangent + side * (accepted - lateral);
                            break;
                        }
                        accepted = Mathf.Lerp(lateral, accepted, 0.5f);
                    }
                }
            }
        }
        WriteMovement((constrained - offset) / dt);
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
        motion.moveVelocity = Vector3.zero;
        motion.momentumVelocity = rope.swingVelocity;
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
