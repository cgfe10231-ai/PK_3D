// 功能：转向绳主动转向前的自然单摆。
// 使用位置：由 RopeSteeringState 持有和调用。
// 负责：切向重力积分、定长摆荡、实际位移后的约束修正、速度重新投影、最低点速度损耗。
// 不负责：输入、状态切换、水平转向、释放判断、镜头及重力配置计算。
using UnityEngine;

internal sealed class RopeSteeringPendulum
{
    private readonly RopeController rope;
    private readonly PlayerMotor motor;
    private readonly RopeData config;
    private bool descending;

    //保存入绳时确定的竖直摆荡平面的法向量
    private readonly Vector3 swingPlaneNormal;

    internal RopeSteeringPendulum(RopeController rope, RopeData config)
    {
        this.rope = rope;
        this.config = config;
        motor = rope.player.GetComponent<PlayerMotor>();

        Vector3 offset =
            rope.player.transform.position - rope.grapplePoint;

        Vector3 horizontal = Vector3.ProjectOnPlane(
            offset, Vector3.up);

        if (horizontal.sqrMagnitude < 0.0001f)
            horizontal = Vector3.ProjectOnPlane(
                rope.swingVelocity, Vector3.up);

        if (horizontal.sqrMagnitude < 0.0001f)
            horizontal = Vector3.forward;

        swingPlaneNormal = Vector3.Cross(
            Vector3.up, horizontal).normalized;

        rope.swingVelocity = Vector3.ProjectOnPlane(
            rope.swingVelocity, swingPlaneNormal);

        descending = rope.swingVelocity.y < 0f;
    }

    internal void Swing(Vector3 gravityDelta, float dt)
    {
        Vector3 ropeDir = GetRopeDirection();
        RopeRuntimeTrace.Swing(rope, config, ropeDir, gravityDelta);
        rope.swingVelocity += gravityDelta;
        rope.swingVelocity = Vector3.ProjectOnPlane(
            rope.swingVelocity, swingPlaneNormal);
        RopeRuntimeTrace.Node("Swing.AfterGravity", rope);
        rope.swingVelocity = Vector3.ProjectOnPlane(rope.swingVelocity, ropeDir);

        RopeRuntimeTrace.Node("Swing.AfterProjection", rope);
        Vector3 before = rope.player.transform.position;
        Vector3 tangent = rope.swingVelocity;
        CollisionFlags contacts = motor.ExecuteDisplacement(tangent * dt);
        RopeRuntimeTrace.Node("Swing.AfterMove", rope, contacts);
        Vector3 traceBeforeCorrection = rope.player.transform.position;
        contacts |= EnforceFixedLength();

        if (RopeRuntimeTrace.Active)
            RopeRuntimeTrace.Line("Swing.CorrectionResult", $"actualCorrection={rope.player.transform.position - traceBeforeCorrection:G9} combinedFlags={contacts} descendingBefore={descending}");
        // if (PassedLowestPoint(before, tangent, contacts))
        bool tracePassed = PassedLowestPoint(before, tangent, contacts);
        if (tracePassed)
            rope.swingVelocity *= config.basicLowestPointVelocityRetain;
        if (RopeRuntimeTrace.Active)
            RopeRuntimeTrace.Line("Swing.AfterLowestPoint", $"passed={tracePassed} descending={descending} retain={config.basicLowestPointVelocityRetain:G9} velocity={rope.swingVelocity:G9} flags={contacts}");
    }

    private Vector3 GetRopeDirection()
    {
        Vector3 offset =
            rope.player.transform.position - rope.grapplePoint;

        offset = Vector3.ProjectOnPlane(
            offset, swingPlaneNormal);

        if (offset.sqrMagnitude < 0.0001f)
            return Vector3.down;

        return offset.normalized;
    }

    private bool PassedLowestPoint(Vector3 before, Vector3 tangent, CollisionFlags contacts)
    {
        // 碰撞或约束修正受阻时，不沿用碰撞前的下降记录。
        if (contacts != CollisionFlags.None)
        {
            descending = false;
            return false;
        }

        Vector3 displacement = rope.player.transform.position - before;
        if (Vector3.Dot(displacement, tangent) <= 0f)
            return false;

        // 实际下降后保留记录，竖直速度恰好为零时等待后续上升。
        if (displacement.y < 0f && tangent.y < 0f && rope.swingVelocity.y <= 0f)
            descending = true;

        if (!descending || rope.swingVelocity.y <= 0f)
            return false;

        descending = false;
        return true;
    }

    private CollisionFlags EnforceFixedLength()
    {
        Vector3 offset = rope.player.transform.position - rope.grapplePoint;
        float distance = offset.magnitude;

        if (distance <= 0.0001f)
        {
            RopeRuntimeTrace.Node("Swing.CorrectionAndReprojectionSkipped", rope);
            return CollisionFlags.None;
        }

        Vector3 constrainedPosition =
        rope.grapplePoint + GetRopeDirection() * rope.ropeLength;
        
        Vector3 correction = constrainedPosition - rope.player.transform.position;

        CollisionFlags contacts = CollisionFlags.None;
        if (correction.sqrMagnitude > 0.000001f)
        {
            RopeRuntimeTrace.Stack("Pendulum.Correction.Stack");
            contacts = motor.ExecuteDisplacement(correction);
        }

        RopeRuntimeTrace.Node("Swing.AfterCorrection", rope, contacts);
        Vector3 ropeDir = GetRopeDirection();
        rope.swingVelocity = Vector3.ProjectOnPlane(rope.swingVelocity, ropeDir);
        RopeRuntimeTrace.Node("Swing.AfterReprojection", rope, contacts);
        if (RopeRuntimeTrace.Active)
            RopeRuntimeTrace.Line("Swing.Constraint", $"requestedCorrection={correction:G9} correctedRadial={ropeDir:G9}");
        return contacts;
    }
}
