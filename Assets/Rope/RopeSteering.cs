// 原功能：计算转向绳的切向单位方向。
// 功能：计算转向绳的水平单位方向。
// 使用位置：由 RopeSteeringState 调用，无需挂载。
// 原职责：合并观察方向与左右偏置，在绳索切平面内限角转向。
// 负责：合并水平观察方向与左右偏置，绕世界 Y 轴限角转向。
// 不负责：输入采集、速度与物理计算、移动、状态生命周期或镜头表现。
using UnityEngine;

public static class RopeSteering
{
    /* 原三维转向，保留供对照。
    public static Vector3 Turn(Vector3 tangent, Vector3 radial, Vector3 view,
        // Vector3 horizontalRight, float horizontalInput, RopeData config, float deltaTime)
        Vector3 horizontalRight, float horizontalInput, float swingControl, float maxAngleDegrees)
    {
        // Vector3 target = view + horizontalRight * (horizontalInput * config.swingControl);
        Vector3 target = view + horizontalRight * (horizontalInput * swingControl);
        target = Vector3.ProjectOnPlane(target, radial);
        if (target.sqrMagnitude < 0.000001f)
            return tangent;

        // 用径向轴确定旋转平面，即使目标正好反向也不会转出切平面。
        float angle = Vector3.SignedAngle(tangent, target.normalized, radial);
        // float limit = Mathf.Max(0f, config.steeringTurnRate * deltaTime);
        float limit = Mathf.Max(0f, maxAngleDegrees);
        float step = Mathf.Clamp(angle, -limit, limit);
        Vector3 turned = Quaternion.AngleAxis(step, radial) * tangent;
        return Vector3.ProjectOnPlane(turned, radial).normalized;
    }
    */
    public static Vector3 Turn(Vector3 horizontal, Vector3 view, Vector3 horizontalRight,
        float horizontalInput, float swingControl, float maxAngleDegrees)
    {
        return Turn(horizontal, view, horizontalRight, horizontalInput, swingControl,
            maxAngleDegrees, out _, out _);
    }

    public static Vector3 Turn(Vector3 horizontal, Vector3 view, Vector3 horizontalRight,
        float horizontalInput, float swingControl, float maxAngleDegrees,
        out float actualTurnAngle, out bool aligned)
    {
        actualTurnAngle = 0f;
        aligned = false;
        horizontal.y = view.y = horizontalRight.y = 0f;
        horizontal.Normalize();
        // 先归一化水平视线，俯仰角不改变 A/D 的相对权重。
        if (view.sqrMagnitude < 0.000001f)
            return horizontal;

        Vector3 target = view.normalized + horizontalRight.normalized * (horizontalInput * swingControl);
        if (target.sqrMagnitude < 0.000001f)
            return horizontal;

        float angle = Vector3.SignedAngle(horizontal, target, Vector3.up);
        // float step = Mathf.Clamp(angle, -maxAngleDegrees, maxAngleDegrees);
        // return (Quaternion.AngleAxis(step, Vector3.up) * horizontal).normalized;
        // 只记录实际绕 Y 轴施加的限幅转角，目标无效时不报告对齐。
        actualTurnAngle = Mathf.Clamp(angle, -maxAngleDegrees, maxAngleDegrees);
        aligned = actualTurnAngle == angle;
        return (Quaternion.AngleAxis(actualTurnAngle, Vector3.up) * horizontal).normalized;
    }
}
