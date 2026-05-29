// 完整逻辑  RopeIdleState  --  RopeThrowState -- RopeSwingState -- RopeExitState

using UnityEngine;

public class RopeController
{
    public PlayerController player;

    public RopeStateMachine stateMachine;

    // 当前绳索数据
    public RopeData currentRope;

    // 当前挂点
    public RopePoint currentPoint;

    // 抓取点
    public Vector3 grapplePoint;

    // 摆荡速度
    public Vector3 swingVelocity;

    // 绳长
    public float ropeLength;

    // 是否摆荡
    public bool isSwinging;

    public RopeController(PlayerController player)
    {
        this.player = player;

        //实例化绳子  防空指针爆炸
        currentRope = player.currentRope;



        stateMachine =
            new RopeStateMachine();

        stateMachine.SwitchState(
            new RopeIdleState(this));
    }

    public void Update()
    {
        stateMachine.Update();
    }
}