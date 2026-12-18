// 功能：沿入绳时确定的方向执行弹射绳直线牵引。
// 使用位置：由 RopeStateMachine 创建和派发，无需挂载。
// 负责：速度继承、弹性牵引、端点位移处理、运动槽写入和释放动量交接。
// 不负责：选绳、释放判断、状态切换和生命周期调度、最终移动、镜头、HUD 或其他绳索运动。
using UnityEngine;

public sealed class RopeLaunchState : IRopeState
{
    private readonly RopeController rope;
    private readonly PlayerMotionData motion;
    private readonly RopeData config;
    private Vector3 direction;
    private float speed;
    private bool previousUseGravity;

    internal float Elapsed { get; private set; }
    internal float AutoReleaseTime => config.autoReleaseTime;
    internal bool AtAnchor => rope.player.transform.position == rope.grapplePoint;

    public RopeLaunchState(RopeController rope)
    {
        this.rope = rope;
        motion = rope.player.motionData;
        config = rope.currentRope;
    }

    public void Enter()
    {
        rope.player.state.ropeOverrideMovement = true;
        previousUseGravity = motion.useGravity;
        motion.useGravity = false;
        Elapsed = 0f;

        Vector3 offset = rope.grapplePoint - rope.player.transform.position;
        direction = offset.normalized;
        Vector3 inherited = motion.moveVelocity + motion.gravityVelocity +
            motion.momentumVelocity + motion.externalVelocity;
        if (inherited.sqrMagnitude < 0.01f)
            inherited = motion.finalVelocity;
        if (inherited.sqrMagnitude < 0.01f)
            inherited = motion.currentVelocity;

        float minimum = config.minimumForwardSpeed;
        if (rope.ConsumeChain())
            minimum *= config.chainEnterBoostMultiplier;

        speed = Mathf.Max(inherited.magnitude, minimum);
        WritePull(offset.magnitude, Time.deltaTime);
    }

    public void Update()
    {
        float dt = Time.deltaTime;
        Elapsed += dt;
        Vector3 offset = rope.grapplePoint - rope.player.transform.position;
        float remaining = Mathf.Max(0f, Vector3.Dot(offset, direction));
        float strength = config.launchWindupTime > 0f
            ? Mathf.SmoothStep(0f, 1f, Elapsed / config.launchWindupTime)
            : 1f;
        float acceleration = config.elasticity * remaining * strength;
        speed += acceleration * dt;
        WritePull(remaining, dt);
    }

    private void WritePull(float remaining, float dt)
    {
        // 只截断本帧位移，保留完整速率用于脱绳。
        float displacement = Mathf.Min(speed * dt, remaining);
        motion.moveVelocity = dt > 0f ? direction * (displacement / dt) : Vector3.zero;
        motion.gravityVelocity = Vector3.zero;
        motion.momentumVelocity = Vector3.zero;
        motion.externalVelocity = Vector3.zero;
    }

    internal void ReleaseMomentum()
    {
        motion.moveVelocity = Vector3.zero;
        motion.momentumVelocity = direction * (speed * config.totalVelocityRetain);
        rope.isSwinging = false;
        rope.RecordSwingRelease();
    }

    public void Exit()
    {
        motion.moveVelocity = Vector3.zero;
        rope.player.state.ropeOverrideMovement = false;
        motion.useGravity = previousUseGravity;
    }
}
