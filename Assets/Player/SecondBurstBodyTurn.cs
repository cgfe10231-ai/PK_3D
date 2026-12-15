// =========================================
// 功能：第二段弧线爆发期间的身体水平转向。
// 挂载对象：Player。
//
// 负责：
// 1. 接收爆发开始信号，取得身体水平旋转控制权。
// 2. 使用运动链传入的切线和曲线进度，先按非线性角度残差衰减爆发式对齐，再锁定跟随。
// 3. 结束、中断、禁用或销毁时立即释放控制权。
//
// 不负责：
// 1. 摄像机旋转、位置、FOV、侧倾或鼠标输入。
// 2. 贝塞尔曲线生成、采样或计时。
// 3. 玩家位置、速度、动量、重力或游戏状态切换。
// =========================================

using UnityEngine;

public class SecondBurstBodyTurn : MonoBehaviour
{
    [Header("Body Alignment")]
    // [Min(0f)]
    // [Tooltip("初始身体对齐角速度，单位为度/秒。")]
    // [SerializeField]
    // private float alignmentTurnSpeed = 1440f;

    [SerializeField, Range(0.01f, 1f)]
    [Tooltip("身体完成对齐的最晚曲线参数进度。")]
    private float alignmentEndProgress = 0.3f;

    [SerializeField, Min(1f)]
    [Tooltip("初始转身的爆发程度，数值越大，转向越集中于前期。")]
    private float alignmentExponent = 3f;

    [SerializeField, Min(0f)]
    [Tooltip("提前进入锁定阶段的角度容差，单位为度。")]
    private float alignmentTolerance = 0.5f;

    private enum Phase
    {
        Released,
        Aligning,
        Locked
    }

    private Phase phase = Phase.Released;
    private bool hasInitialYawOffset;
    private float initialYawOffset;

    public bool IsOwningYaw => phase != Phase.Released;

    // public void BeginTurn()
    public void BeginTurn(Vector3 initialDirection)
    {
#if UNITY_EDITOR // TASK08
        Task08Trace.Log(GetComponent<PlayerController>(), "Turn.BeginTurn", $"phase={phase} hasOffset={hasInitialYawOffset} initialYawOffset={initialYawOffset:R} endProgress={alignmentEndProgress:R} exponent={alignmentExponent:R} tolerance={alignmentTolerance:R}");
#endif // TASK08
        EndTurn();
        phase = isActiveAndEnabled ? Phase.Aligning : Phase.Released;
        FollowDirection(initialDirection, 0f);
    }

    // public void FollowDirection(Vector3 direction)
    public void FollowDirection(Vector3 direction, float t)
    {
#if UNITY_EDITOR // TASK08
        Task08Trace.Log(GetComponent<PlayerController>(), "Turn.FollowDirection", $"phase={phase} hasOffset={hasInitialYawOffset} initialYawOffset={initialYawOffset:R} t={t:R} tangent={direction.ToString("G9")}");
#endif // TASK08
        if (!IsOwningYaw)
            return;

        direction.y = 0f;
        Vector3 forward = transform.forward;
        forward.y = 0f;

        // 水平朝向不可用时保留当前姿态及阶段。
        if (direction.sqrMagnitude <= 1e-10f || forward.sqrMagnitude <= 1e-10f)
            return;

        float currentBodyYaw = Mathf.Atan2(forward.x, forward.z) * Mathf.Rad2Deg;
        float currentTargetYaw = Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg;
        float yawStep = Mathf.DeltaAngle(currentBodyYaw, currentTargetYaw);

#if UNITY_EDITOR // TASK08
        Task08Trace.Log(GetComponent<PlayerController>(), "Turn.Angles", $"phase={phase} hasOffset={hasInitialYawOffset} initialYawOffset={initialYawOffset:R} currentTargetYaw={currentTargetYaw:R} currentBodyYaw={currentBodyYaw:R} gap={yawStep:R}");
#endif // TASK08
        if (phase == Phase.Aligning)
        {
            // float maxStep = alignmentTurnSpeed * Time.deltaTime;
            // if (Mathf.Abs(yaw) <= maxStep)
            //     phase = Phase.Locked;
            // else
            //     yaw = Mathf.Clamp(yaw, -maxStep, maxStep);

            if (!hasInitialYawOffset)
            {
                initialYawOffset = Mathf.DeltaAngle(currentTargetYaw, currentBodyYaw);
                hasInitialYawOffset = true;
            }

#if UNITY_EDITOR // TASK08
        Task08Trace.Log(GetComponent<PlayerController>(), "Turn.Offset", $"phase={phase} hasOffset={hasInitialYawOffset} initialYawOffset={initialYawOffset:R} ");
#endif // TASK08
            if (Mathf.Abs(yawStep) <= alignmentTolerance || t >= alignmentEndProgress)
            {
                phase = Phase.Locked;
#if UNITY_EDITOR // TASK08
        Task08Trace.Log(GetComponent<PlayerController>(), "Turn.Locked", $"phase={phase} hasOffset={hasInitialYawOffset} initialYawOffset={initialYawOffset:R} ");
#endif // TASK08
            }
            else
            {
                if (t == 0f)
                    return;

                float u = Mathf.Clamp01(t / alignmentEndProgress);
                float residual = Mathf.Pow(1f - u, alignmentExponent);
                float remainingYawOffset = initialYawOffset * residual;
#if UNITY_EDITOR // TASK08
        Task08Trace.Log(GetComponent<PlayerController>(), "Turn.Residual", $"phase={phase} hasOffset={hasInitialYawOffset} initialYawOffset={initialYawOffset:R} remainingYawOffset={remainingYawOffset:R}");
#endif // TASK08

                if (Mathf.Abs(remainingYawOffset) <= alignmentTolerance)
                {
                    phase = Phase.Locked;
#if UNITY_EDITOR // TASK08
        Task08Trace.Log(GetComponent<PlayerController>(), "Turn.Locked", $"phase={phase} hasOffset={hasInitialYawOffset} initialYawOffset={initialYawOffset:R} ");
#endif // TASK08
                }
                else
                {
                    float desiredBodyYaw = currentTargetYaw + remainingYawOffset;
                    yawStep = Mathf.DeltaAngle(currentBodyYaw, desiredBodyYaw);
                }
            }
        }

        // 围绕世界竖轴旋转，保留身体俯仰和侧倾。锁定后直接应用完整角差。
        // transform.Rotate(Vector3.up, yaw, Space.World);
#if UNITY_EDITOR // TASK08
        Task08Trace.Log(GetComponent<PlayerController>(), "Turn.Rotate.Before", $"phase={phase} hasOffset={hasInitialYawOffset} initialYawOffset={initialYawOffset:R} yawStep={yawStep:R}");
#endif // TASK08
        transform.Rotate(Vector3.up, yawStep, Space.World);
#if UNITY_EDITOR // TASK08
        Task08Trace.Log(GetComponent<PlayerController>(), "Turn.Rotate.After", $"phase={phase} hasOffset={hasInitialYawOffset} initialYawOffset={initialYawOffset:R} yawStep={yawStep:R}");
#endif // TASK08
    }

    public void EndTurn()
    {
#if UNITY_EDITOR // TASK08
        Task08Trace.Log(GetComponent<PlayerController>(), "Turn.EndTurn.Before", $"phase={phase} hasOffset={hasInitialYawOffset} initialYawOffset={initialYawOffset:R} ");
#endif // TASK08
        phase = Phase.Released;
        hasInitialYawOffset = false;
        initialYawOffset = 0f;
#if UNITY_EDITOR // TASK08
        Task08Trace.Log(GetComponent<PlayerController>(), "Turn.EndTurn.After", $"phase={phase} hasOffset={hasInitialYawOffset} initialYawOffset={initialYawOffset:R} ");
#endif // TASK08
    }

    private void OnDisable()
    {
        EndTurn();
    }

    private void OnDestroy()
    {
        EndTurn();
    }
}
