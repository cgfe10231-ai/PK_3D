using UnityEngine;

// =========================================
// 功能：第一段爆发残余动量的落地交接与有限时间制动。
// 使用位置：PlayerController 持有，每个玩家独立一份，无需挂载。
// 负责：跟踪本轮速度来源、确认落地、计算水平制动速度、释放处理权。
// 不负责：状态切换、最终移动、重力、镜头、输入、滑铲、摆荡、
//         第二段爆发或动量槽。
// =========================================
public sealed class BurstLandingMomentum
{
    private readonly PlayerController player;
    private bool tracking;
    private bool landed;
    private Vector3 expectedVelocity;
    private Vector3 initialVelocity;
    private float duration;
    private float elapsed;

    public BurstLandingMomentum(PlayerController player)
    {
        this.player = player;
    }

    // 只由第一段本身标记来源。空中通用衰减只能更新已有标记。
    public void BeginBurst()
    {
        Release();
        tracking = true;
        RecordVelocity();
    }

    public void RecordVelocity()
    {
        if (!tracking || landed)
            return;

        expectedVelocity = player.motionData.momentumVelocity;
        if (expectedVelocity.sqrMagnitude == 0f)
            tracking = false;
    }

    public void Release()
    {
        // 只清理本模块的记录，绝不覆盖接管者的速度。
        tracking = false;
        landed = false;
        expectedVelocity = Vector3.zero;
        initialVelocity = Vector3.zero;
        elapsed = 0f;
        duration = 0f;
    }

    private bool OwnsVelocity()
    {
        if (!tracking)
            return false;

        IPlayerState state = player.GetCurrentState();
        if (player.state.ropeOverrideMovement || player.state.isStateLocked ||
            !(state is MomentumBurstState || state is BurstWindowState || state is RunState) ||
            !expectedVelocity.Equals(player.motionData.momentumVelocity))
        {
            // Release();
            // 失去写入权不应抹掉 Motor 已确认、状态尚未消费的接触。
            tracking = false;
            return false;
        }

        return true;
    }

    // public bool TryLand()
    public bool TryConfirmLanding()
    {
        // Motor 先检测到落地时，保留中断信号供状态消费，即使速度已经归零。
        if (landed)
            return true;

        // 旧近地判据已停用：
        // 与 PlayerEnvironmentSensor.CheckGround 使用相同参数，按当前脚底位置取样。
        // PlayerEnvironmentSensor sensor = player.sensor;
        // if (!Physics.CheckSphere(sensor.groundCheck.position, sensor.groundDistance, sensor.groundMask))
        if (!player.sensor.HasBurstGroundContact)
            return false;

        // 即使动量已经耗尽，也要把真实接触传给窗口。失去速度写入权时不写速度。
        bool owns = OwnsVelocity();
        landed = true;
        if (!owns)
            return true;

        initialVelocity = Vector3.ProjectOnPlane(expectedVelocity, Vector3.up);
        float speed = initialVelocity.magnitude;
        if (speed > 0f)
        {
            duration = Mathf.Min(player.moveConfig.landingBrakeDuration,
                3f * player.moveConfig.landingMaxBrakeDistance / speed);
        }

        tracking = duration > 0f;
        expectedVelocity = tracking ? initialVelocity : Vector3.zero;
        player.motionData.momentumVelocity = expectedVelocity;
        return true;
    }

    // 仅由 HandleMomentum 推进一次。返回 true 时本次移动不再使用通用衰减。
    public bool TryBrake(float deltaTime)
    {
        // if (!OwnsVelocity() || !TryLand())
        // Motor 先更新时，即使没有可制动的速度，也要为爆发或窗口保留落地信号。
        bool owns = OwnsVelocity();
        if (!owns && !(player.GetCurrentState() is MomentumBurstState) &&
            !(player.GetCurrentState() is BurstWindowState))
            return false;

        if (!TryConfirmLanding() || !owns)
            return false;

        if (!tracking)
            return true;

        if (elapsed >= duration)
        {
            player.motionData.momentumVelocity = Vector3.zero;
            tracking = false;
            return true;
        }

        if (deltaTime <= 0f)
            return true;

        float end = Mathf.Min(elapsed + deltaTime, duration);
        float a = 1f - Mathf.Clamp01(elapsed / duration);
        float b = 1f - Mathf.Clamp01(end / duration);

        // V(t) = V0 * (1 - t/T)^2。Motor 对整帧做一次 Move，
        // 故传入区间积分除以整帧时长，跨越 T 的部分贡献为零。
        float scale = (end - elapsed) / deltaTime * (a * a + a * b + b * b) / 3f;
        expectedVelocity = initialVelocity * scale;
        player.motionData.momentumVelocity = expectedVelocity;
        elapsed = end;
        return true;
    }
}
