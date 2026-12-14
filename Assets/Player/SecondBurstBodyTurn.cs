// =========================================
// 功能：第二段弧线爆发期间的身体水平转向。
// 挂载对象：Player。
//
// 负责：
// 1. 接收爆发开始信号，取得身体水平旋转控制权。
// 2. 使用运动链传入的当前切线，先限速对齐，再锁定跟随。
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
    [Min(0f)]
    [Tooltip("初始身体对齐角速度，单位为度/秒。")]
    [SerializeField]
    private float alignmentTurnSpeed = 1440f;

    private enum Phase
    {
        Released,
        Aligning,
        Locked
    }

    private Phase phase = Phase.Released;

    public bool IsOwningYaw => phase != Phase.Released;

    public void BeginTurn()
    {
        phase = isActiveAndEnabled ? Phase.Aligning : Phase.Released;
    }

    public void FollowDirection(Vector3 direction)
    {
        if (!IsOwningYaw)
            return;

        direction.y = 0f;
        Vector3 forward = transform.forward;
        forward.y = 0f;

        // 水平朝向不可用时保留当前姿态及阶段。
        if (direction.sqrMagnitude <= 1e-10f || forward.sqrMagnitude <= 1e-10f)
            return;

        float yaw = Mathf.DeltaAngle(
            Mathf.Atan2(forward.x, forward.z) * Mathf.Rad2Deg,
            Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg
        );

        if (phase == Phase.Aligning)
        {
            float maxStep = alignmentTurnSpeed * Time.deltaTime;
            if (Mathf.Abs(yaw) <= maxStep)
                phase = Phase.Locked;
            else
                yaw = Mathf.Clamp(yaw, -maxStep, maxStep);
        }

        // 围绕世界竖轴旋转，保留身体俯仰和侧倾。锁定后直接应用完整角差。
        transform.Rotate(Vector3.up, yaw, Space.World);
    }

    public void EndTurn()
    {
        phase = Phase.Released;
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
