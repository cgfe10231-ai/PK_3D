using UnityEngine;

// 负责摆荡状态
public class RopeSwingState : IRopeState
{
    private RopeController rope;

    public RopeSwingState(RopeController rope)
    {
        this.rope = rope;
    }

    // 进入摆荡
    public void Enter()
    {
        // 绳索接管运动
        rope.player.ropeOverrideMovement = true;

        // 记录当前绳长
        rope.ropeLength = Vector3.Distance(
            rope.player.transform.position,
            rope.grapplePoint);

        // 继承玩家当前速度
        rope.swingVelocity =
            rope.player.velocity;
    }

    public void Update()
    {
        Swing();

        // 松开右键退出摆荡
        if (Input.GetMouseButtonUp(1))
        {
            ExitSwing();
        }
    }

    public void Exit()
    {
        // 恢复玩家控制
        rope.player.ropeOverrideMovement = false;
    }

    void Swing()
    {
        // 绳方向
        Vector3 ropeDir =
            (rope.player.transform.position
            - rope.grapplePoint).normalized;

        // 去除径向速度
        rope.swingVelocity =
            Vector3.ProjectOnPlane(
                rope.swingVelocity,
                ropeDir);

        // 重力
        rope.swingVelocity +=
            Vector3.down
            * rope.player.gravity
            * Time.deltaTime;

        // 阻尼
        rope.swingVelocity *=
            rope.currentRope.damping;

        // 移动
        rope.player.controller.Move(
            rope.swingVelocity
            * Time.deltaTime);

        // ===== 绳长约束 =====

        Vector3 offset =
            rope.player.transform.position
            - rope.grapplePoint;

        offset =
            offset.normalized
            * rope.ropeLength;

        rope.player.transform.position =
            rope.grapplePoint + offset;
    }

    void ExitSwing()
    {
        // 动量继承回玩家
        rope.player.velocity =
            rope.swingVelocity;

        rope.isSwinging = false;

        // 返回 Idle
        rope.stateMachine.SwitchState(
            new RopeIdleState(rope));
    }
}

