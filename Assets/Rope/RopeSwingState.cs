using UnityEngine;

public class RopeSwingState : IRopeState
{
    private RopeController rope;

    private float swingTimer;
    private float autoReleaseTime = 0.8f;

    public RopeSwingState(RopeController rope)
    {
        this.rope = rope;
    }

    public void Enter()
    {
        rope.player.state.ropeOverrideMovement = true;

        swingTimer = 0f;

        rope.ropeLength =
            Vector3.Distance(
                rope.player.transform.position,
                rope.grapplePoint);

        // 继承真实速度 
        rope.swingVelocity =
            rope.player.motionData.currentVelocity;


        // 如果速度太小
        // 给一个面朝方向的初速度
        if (rope.swingVelocity.magnitude < 3f)
        {
            rope.swingVelocity =
                rope.player.transform.forward * 10f;
        }
    }

    public void Update()
    {
        swingTimer += Time.deltaTime;

        Swing();

        if (swingTimer >= autoReleaseTime)
        {
            ExitSwing();
            return;
        }

        if (Input.GetMouseButtonUp(1))
        {
            ExitSwing();
        }
    }

    public void Exit()
    {
        rope.player.state.ropeOverrideMovement = false;

        Debug.Log("退出摆荡");
    }

    private void Swing()
    {
        Vector3 playerPos =
            rope.player.transform.position;

        Vector3 ropeDir =
            (playerPos - rope.grapplePoint).normalized;

        // =====================================
        // 弱重力
        // =====================================

        rope.swingVelocity +=
            Vector3.up *
            rope.player.moveConfig.gravity *
            0.1f *
            Time.deltaTime;

        // =====================================
        // 删除拉长绳子的速度
        // =====================================

        rope.swingVelocity =
            Vector3.ProjectOnPlane(
                rope.swingVelocity,
                ropeDir);

        // =====================================
        // 移动
        // =====================================

        rope.player.controller.Move(
            rope.swingVelocity *
            Time.deltaTime);

        // =====================================
        // 长度限制
        // 超出才拉回
        // =====================================

        Vector3 offset =
            rope.player.transform.position -
            rope.grapplePoint;

        float distance =
            offset.magnitude;

        if (distance > rope.ropeLength)
        {
            rope.player.transform.position =
                rope.grapplePoint +
                offset.normalized *
                rope.ropeLength;
        }

        // =====================================
        // Debug
        // =====================================

        Debug.DrawLine(
            rope.grapplePoint,
            rope.player.transform.position,
            Color.red);

        Debug.DrawRay(
            rope.player.transform.position,
            rope.swingVelocity,
            Color.green);
    }

    private void ExitSwing()
    {
        // ?  存疑
        rope.player.motionData.momentumVelocity =
            rope.swingVelocity;

            Debug.Log(
"ExitSwing="
+ rope.swingVelocity);

        rope.isSwinging = false;

        Debug.Log(
            $"摆荡结束 继承速度:{rope.swingVelocity}");

        rope.stateMachine.SwitchState(
            new RopeIdleState(rope));
    }
}