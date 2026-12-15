using UnityEngine;

// =========================================
// 第二段弧线爆发
//
// 职责：
// 1. 读取 SecondBezierAim 的曲线方向
// 2. 使用第一段遗留的 MomentumVelocity 速度
// 3. 将“当前弧线切线 × 继承速度”写入
//    PlayerMotionData.momentumVelocity
//
// 不负责：
// 1. CharacterController.Move()
// 2. 玩家位置
// 3. 坐标转换
// 4. Overlay
// 5. A / B
// 6. 创建贝塞尔曲线
//
// PlayerMotor 才负责最终移动。
// =========================================

public class SecondBurstState : IPlayerState ,IGravityProvider
{
    // =========================================
    // 玩家
    // =========================================

    private readonly PlayerController player;

    // =========================================
    // 贝塞尔曲线
    // =========================================

    private SecondBezierAim bezierAim;

    // =========================================
    // 爆发计时
    // =========================================

    private float timer;

    // =========================================
    // 从第一段继承的爆发速度
    // =========================================

    private float inheritedSpeed;

    // =========================================
    // 是否正在第二段爆发
    // =========================================

    private bool bursting;

    private SecondBurstBodyTurn bodyTurn;

    private void ReleaseBodyTurn()
    {
#if UNITY_EDITOR // TASK08
        Task08Trace.Log(player, "ReleaseBodyTurn.Before");
#endif // TASK08
        if (bodyTurn)
            bodyTurn.EndTurn();

        bodyTurn = null;
#if UNITY_EDITOR // TASK08
        Task08Trace.Log(player, "ReleaseBodyTurn.After");
#endif // TASK08
    }

    // =========================================
    // 第二段持续时间
    // =========================================

    // [Header("Second Burst")]
    // public float duration = 0.25f;
    public float duration;


    // =========================================
    // 构造
    // =========================================

    public SecondBurstState(PlayerController player)
    {
        this.player = player;
    }

    public GravityProfile GetGravityProfile()
    {
        return GravityProfile.Zero;
    }


    // =========================================
    // Enter
    //
    // SecondAimState
    //      ↓
    // StateMachine
    //      ↓
    // SecondBurstState.Enter()
    // =========================================

    public void Enter()
    {
#if UNITY_EDITOR // TASK08
        Task08Trace.Log(player, "SecondBurstState.Enter");
#endif // TASK08
        timer = 0f;
        bursting = false;
        ReleaseBodyTurn();

        Debug.Log(
            "<color=#FF00FF>" +
            "[SecondBurst] ENTER" +
            "</color>"
        );


        // =====================================
        // Player
        // =====================================

        if (player == null)
        {
            Debug.LogError(
                "[SecondBurst] " +
                "PlayerController = NULL"
            );

            return;
        }


        duration = player.moveConfig.secondBurstDuration;

        // =====================================
        // SecondBezierAim
        //
        // 这里只读取已经准备好的结果
        // =====================================

        bezierAim =
            player.secondBezierAim;

        if (bezierAim == null)
        {
            Debug.LogError(
                "[SecondBurst] " +
                "SecondBezierAim = NULL"
            );

            return;
        }


        // =====================================
        // 贝塞尔必须已经准备完成
        // =====================================

        if (!bezierAim.IsComplete)
        {
            Debug.LogError(
                "[SecondBurst] " +
                "SecondBezierAim 尚未完成"
            );

            return;
        }


        // =====================================
        // 继承第一段 MomentumVelocity
        //
        // 注意：
        // 这里只读取速度。
        // 不自己制造一个新速度。
        // =====================================

        // inheritedSpeed =
        //     player.motionData.momentumVelocity.magnitude;
        inheritedSpeed = player.momentumBurstState.ConsumeInheritedSpeed();


        Debug.Log(
            $"[SecondBurst] " +
            $"Inherited Speed = {inheritedSpeed:F3}"
        );


        if (inheritedSpeed <= 0.001f)
        {
            Debug.LogWarning(
                "[SecondBurst] " +
                "Inherited Momentum Speed = 0"
            );

            player.motionData.momentumVelocity =
                Vector3.zero;

            player.StateMachine.SwitchState(player.runState);
            return;
        }


        // =====================================
        // 开始第二段
        // =====================================

        bursting = true;

#if UNITY_EDITOR // TASK08
        Task08Trace.Curve(player, bezierAim, duration);
#endif // TASK08
        bodyTurn = player.GetComponent<SecondBurstBodyTurn>();
        if (bodyTurn && bodyTurn.isActiveAndEnabled)
            // bodyTurn.BeginTurn();
            bodyTurn.BeginTurn(bezierAim.GetDirection(0f));


        Debug.Log(
            "<color=#00FF88>" +
            "[SecondBurst] " +
            "BEZIER RESULT ACCEPTED" +
            "</color>"
        );

        Debug.Log(
            $"[SecondBurst] " +
            $"Bezier Start = " +
            $"{bezierAim.GetStartPoint()}"
        );

        Debug.Log(
            $"[SecondBurst] " +
            $"Bezier Control = " +
            $"{bezierAim.GetControlPoint()}"
        );

        Debug.Log(
            $"[SecondBurst] " +
            $"Bezier End = " +
            $"{bezierAim.GetEndPoint()}"
        );
    }


    // =========================================
    // Update
    //
    // 这里只计算：
    //
    // t
    // ↓
    // Bezier Direction
    // ↓
    // MomentumVelocity
    //
    // 不执行 CharacterController.Move()
    // =========================================

    public void Update()
    {
#if UNITY_EDITOR // TASK08
        Task08Trace.Log(player, "SecondBurstState.Update");
#endif // TASK08
        if (!bursting)
            return;

        if (bezierAim == null)
        {
            Debug.LogError(
                "[SecondBurst] " +
                "SecondBezierAim = NULL"
            );

            player.motionData.momentumVelocity =
                Vector3.zero;

            bursting = false;
            ReleaseBodyTurn();

            return;
        }


        // =====================================
        // 推进时间
        // =====================================

        timer += Time.deltaTime;


        float t;

        if (duration <= 0.0001f)
        {
            t = 1f;
        }
        else
        {
            t =
                timer /
                duration;

            t =
                Mathf.Clamp01(t);
        }


        // =====================================
        // 直接读取贝塞尔曲线当前切线
        //
        // 这是第二段的运动方向
        // =====================================

        Vector3 direction =
            bezierAim.GetDirection(t);

#if UNITY_EDITOR // TASK08
        Task08Trace.Tangent(player, t, direction);
#endif // TASK08
        if (bodyTurn && bodyTurn.isActiveAndEnabled)
            // bodyTurn.FollowDirection(direction);
            bodyTurn.FollowDirection(direction, t);


        // =====================================
        // 切线方向有效
        // =====================================

        if (direction.sqrMagnitude >
            0.0001f)
        {
            direction.Normalize();


            // =================================
            // 继承速度
            //
            // Direction × Speed
            // =================================

            player.motionData.momentumVelocity =
                direction *
                inheritedSpeed;


            Debug.DrawRay(
                player.transform.position,
                direction * 3f,
                Color.yellow
            );
        }


        // =====================================
        // 第二段结束
        // =====================================

        if (t >= 1f)
        {
            bursting = false;
            ReleaseBodyTurn();


            player.motionData.momentumVelocity =
                Vector3.zero;


            Debug.Log(
                "<color=#FFD700>" +
                "[SecondBurst] " +
                "BEZIER BURST COMPLETE" +
                "</color>"
            );


            player.StateMachine.SwitchState(
                player.runState
            );
        }
    }


    // =========================================
    // Exit
    // =========================================

    public void Exit()
    {
#if UNITY_EDITOR // TASK08
        Task08Trace.Log(player, "SecondBurstState.Exit");
#endif // TASK08
        bursting = false;
        ReleaseBodyTurn();
        timer = 0f;


        Debug.Log(
            "[SecondBurst] EXIT"
        );
    }
}