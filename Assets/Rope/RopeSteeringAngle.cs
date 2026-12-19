// 功能：按实际水平转角计算转向绳的累计角度和速度保留比例。
// 使用位置：每个 RopeSteeringState 独立持有，无需挂载。
// 负责：累计左右转角的绝对值、计算剩余角度及本次转角的速度保留系数。
// 不负责：目标方向、转向触发、移动、重力、释放判断或状态切换。
using UnityEngine;

internal sealed class RopeSteeringAngle
{
    private float totalAngle;

    internal float Remaining(float maxAngle)
    {
        return Mathf.Max(0f, maxAngle - totalAngle);
    }

    internal float Accumulate(float actualTurnAngle, float maxAngle, float totalVelocityRetain)
    {
        float consumed = Mathf.Min(Mathf.Abs(actualTurnAngle), Remaining(maxAngle));
        if (consumed <= 0f)
            return 1f;

        totalAngle += consumed;
        return Mathf.Pow(Mathf.Clamp01(totalVelocityRetain), consumed / maxAngle);
    }
}
