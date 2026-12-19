// 功能：计算归一化运动阶段。
// 使用位置：绳索运动状态提供重力配置时调用，无需挂载。
// 负责：将实际径向或剩余牵引距离转换为曲线横坐标。
// 不负责：状态判断、曲线评价、重力计算、运动数据写入或角色移动。
using UnityEngine;

public static class RopeGravityPhase
{
    public static float Swing(Vector3 position, Vector3 anchor)
    {
        Vector3 radial = (position - anchor).normalized;
        return Mathf.Clamp01(1f - Vector3.Dot(radial, Vector3.down));
    }

    public static float Pull(float remaining, float initialDistance)
    {
        // 零距离连接时已经抵达目标。
        return initialDistance > 0f ? Mathf.Clamp01(1f - remaining / initialDistance) : 1f;
    }
}
