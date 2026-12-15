using System;

// 功能：预测第一段结束后脚底接触地面及进入缓冲区的时间。
// 使用位置：BurstWindowState 收到第二次右键时调用，无需挂载。
// 负责：只读合成速度与配置，计算竖直接触时间及单帧跨越风险。
// 不负责：环境检测、运动数据写入、速度合成、制动、输入或状态切换。
public static class BurstLandingPrediction
{
    public static bool EntersBuffer(float distance, PlayerMotionData motion,
        PlayerMoveConfig config, float deltaTime)
    {
        double downSpeed = -motion.finalVelocity.y;
        double gravity = motion.useGravity ? -config.gravity : 0d;
        double bufferGap = distance - config.burstLandingBufferMm * 0.001d;
        double contactTime = TimeToDistance(distance, downSpeed, gravity);
        double bufferTime = TimeToDistance(bufferGap, downSpeed, gravity);

        // Motor 先更新速度再移动，单帧下降量可能超过连续解。
        double stepDown = (downSpeed + gravity * deltaTime) * deltaTime;
        return contactTime <= deltaTime || bufferTime <= deltaTime ||
               stepDown >= bufferGap;
    }

    private static double TimeToDistance(double gap, double downSpeed, double gravity)
    {
        if (gap <= 0d)
            return 0d;
        if (gravity == 0d)
            return downSpeed > 0d ? gap / downSpeed : double.PositiveInfinity;

        double discriminant = downSpeed * downSpeed + 2d * gravity * gap;
        if (discriminant < 0d || (gravity < 0d && downSpeed <= 0d))
            return double.PositiveInfinity;

        // 取最早的未来解，按速度符号避免相近数相减。
        double root = Math.Sqrt(discriminant);
        return downSpeed < 0d
            ? (root - downSpeed) / gravity
            : 2d * gap / (root + downSpeed);
    }
}
