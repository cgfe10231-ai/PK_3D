using UnityEngine;

// =========================================
// 功能：第一段爆发后，预测下一步位移、局部落地时间和二段输入缓冲。
// 使用位置：PlayerMotor 的窗口只读查询，普通计算类，无需挂载。
// 负责：根据传入的速度、加速度、地面间距和路径命中结果进行数学计算。
// 不负责：环境查询、执行重力或移动、输入、制动、状态切换和幕布。
// =========================================
public static class BurstLandingPrediction
{
    public enum Region { Airborne, Buffer, Contact }

    public readonly struct Result
    {
        public readonly Region region;
        public readonly Vector3 displacement;
        public readonly float timeToGround;

        public Result(Region region, Vector3 displacement, float timeToGround)
        {
            this.region = region;
            this.displacement = displacement;
            this.timeToGround = timeToGround;
        }
    }

    // 向下为正。无地面或没有未来交点时返回正无穷。
    public static float ContactTime(float height, float downSpeed, float downAcceleration)
    {
        if (float.IsInfinity(height) || float.IsNaN(height))
            return float.PositiveInfinity;

        double h = System.Math.Max(0d, height);
        double v = downSpeed;
        double g = downAcceleration;
        if (h == 0d && v >= 0d)
            return 0f;
        if (g == 0d)
            return v > 0d ? (float)(h / v) : float.PositiveInfinity;

        double discriminant = v * v + 2d * g * h;
        if (discriminant < 0d || (g < 0d && v <= 0d))
            return float.PositiveInfinity;

        double root = System.Math.Sqrt(discriminant);
        // 下降时使用等价有理式，避免两个接近的大数相减。
        return v > 0d ? (float)(2d * h / (v + root)) : (float)((root - v) / g);
    }

    public static Vector3 NextDisplacement(Vector3 velocityAfterIntegration, float dt)
    {
        return dt > 0f ? velocityAfterIntegration * dt : Vector3.zero;
    }

    public static Result Evaluate(bool contact, float gap, float destinationGap,
        bool crossesBuffer, float epsilon, Vector3 step, float downSpeed, float downAcceleration)
    {
        if (contact)
            return new Result(Region.Contact, step, 0f);

        // 终点间距以起步时的脚底高度为基准。中途命中由沿整段位移的扫掠补足。
        bool buffered = gap <= epsilon || destinationGap + step.y <= epsilon || crossesBuffer;
        return new Result(buffered ? Region.Buffer : Region.Airborne, step,
            ContactTime(gap, downSpeed, downAcceleration));
    }
}
