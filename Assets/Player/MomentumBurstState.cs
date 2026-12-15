using UnityEngine;

// 动量爆发状态  第一段爆发  
public class MomentumBurstState : IPlayerState
{
    private readonly PlayerController player;

    private Vector3 direction;
    private float traveledDistance;

    // ==========================================
    // Burst 参数
    // ==========================================

    public float maxDistance = 20f;
    public float burstSpeed = 30f;

    // ==========================================
    // 反射后的镜头转向
    // ==========================================

    private bool rotatingToReflectedDirection;
    private bool pendingBurstEnd;

    private Quaternion targetRotation;
    private float rotationTimer;

    public float reflectionTurnDuration = 0.15f;

    // ==========================================
    // 速度是否交给下一状态继承
    // ==========================================

    private bool preserveVelocityForNextState;
    private float pendingInheritedSpeed;

    public float ConsumeInheritedSpeed()
    {
        float speed = pendingInheritedSpeed;
        pendingInheritedSpeed = 0f;
        return speed;
    }

    // ==========================================
    // 构造
    // ==========================================

    public MomentumBurstState(PlayerController player)
    {
        this.player = player;
    }

    // ==========================================
    // 外部设置方向
    // ==========================================

    public void SetDirection(Vector3 dir)
    {
        if (dir.sqrMagnitude <= 0.0001f)
        {
            direction = Vector3.zero;
            return;
        }

        direction = dir.normalized;
    }

    // ==========================================
    // Enter
    // ==========================================

    public void Enter()
    {
        pendingInheritedSpeed = 0f;
        traveledDistance = 0f;

        rotatingToReflectedDirection = false;
        pendingBurstEnd = false;

        preserveVelocityForNextState = false;

        // 第一段的初始速度
        player.motionData.momentumVelocity =
            direction * burstSpeed;
        player.burstLandingMomentum.BeginBurst();

        Debug.Log(
            $"<color=#00FF88>[BURST START]</color> " +
            $"dir={direction} " +
            $"speed={burstSpeed:F1}"
        );

        // 第一段开始时，角色先转向一次。
        RotateImmediatelyToDirection();
    }

    // ==========================================
    // Update
    // ==========================================

    public void Update()
    {
        if (player.burstLandingMomentum.TryLand())
        {
            rotatingToReflectedDirection = false;
            pendingBurstEnd = false;
            rotationTimer = 0f;
            preserveVelocityForNextState = true;
            player.aimIndicator.UnlockDirection();
            player.StateMachine.SwitchState(player.runState);
            return;
        }

        // --------------------------------------
        // 1. 更新反射后的镜头转向
        // --------------------------------------

        UpdateReflectionRotation();

        // --------------------------------------
        // 2. 如果距离已经结束，但镜头还没有
        //    完成这一轮转向，先等镜头周期完成
        // --------------------------------------

        if (pendingBurstEnd &&
            !rotatingToReflectedDirection)
        {
            EndBurst();
            return;
        }

        // --------------------------------------
        // 3. 没有有效方向
        // --------------------------------------

        if (direction.sqrMagnitude <= 0.001f)
        {
            EndBurst();
            return;
        }

        // --------------------------------------
        // 4. 预测下一步碰撞
        // --------------------------------------

        float moveDistance =
            burstSpeed * Time.deltaTime;

        bool hitSomething = Physics.SphereCast(
            player.transform.position,
            player.controller.radius,
            direction,
            out RaycastHit hit,
            moveDistance + 0.1f,
            ~0,
            QueryTriggerInteraction.Ignore
        );

        if (hitSomething)
        {
            MomentumAnchor anchor =
                hit.collider.GetComponentInParent<MomentumAnchor>();

            if (anchor != null)
            {
                Debug.Log(
                    $"<color=#FFD700>[BURST ANCHOR]</color> " +
                    $"object={hit.collider.name} " +
                    $"point={hit.point}"
                );

                ReflectBurst(hit, anchor);
                return;
            }

            Debug.Log(
                $"<color=#FF3333>[BURST BLOCK]</color> " +
                $"object={hit.collider.name} " +
                $"point={hit.point}"
            );

            // EndBurst();
            EndBurst(hitObstacle: true);
            return;
        }

        // --------------------------------------
        // 5. 没撞到，继续移动
        // --------------------------------------

        traveledDistance += moveDistance;

        player.motionData.momentumVelocity =
            direction * burstSpeed;
        player.burstLandingMomentum.RecordVelocity();

        // --------------------------------------
        // 6. 第一段距离结束
        // --------------------------------------

        if (traveledDistance >= maxDistance)
        {
            if (rotatingToReflectedDirection)
            {
                // 距离虽然到了，
                // 但是反射后的镜头周期还没有结束。
                pendingBurstEnd = true;
                return;
            }

            EndBurst();
        }
    }

    // ==========================================
    // 反射
    // ==========================================

    private void ReflectBurst(
        RaycastHit hit,
        MomentumAnchor anchor)
    {
        Vector3 oldDirection =
            direction;

        Vector3 reflectedDirection =
            Vector3.Reflect(
                oldDirection,
                hit.normal
            ).normalized;

        // --------------------------------------
        // Scene View 反射可视化
        // --------------------------------------

        Debug.DrawRay(
            hit.point,
            oldDirection * 3f,
            Color.blue,
            2f
        );

        Debug.DrawRay(
            hit.point,
            hit.normal * 2f,
            Color.red,
            2f
        );

        Debug.DrawRay(
            hit.point,
            reflectedDirection * 4f,
            Color.yellow,
            2f
        );

        // --------------------------------------
        // 更新实际移动方向
        // --------------------------------------

        direction =
            reflectedDirection;

        // --------------------------------------
        // 更新速度
        // --------------------------------------

        burstSpeed =
            Mathf.Min(
                burstSpeed * anchor.speedMultiplier,
                80f
            );

        player.motionData.momentumVelocity =
            direction * burstSpeed;

        // --------------------------------------
        // 开始“反射后的镜头转向周期”
        // --------------------------------------

        player.burstLandingMomentum.RecordVelocity();
        BeginReflectionRotation();

        // --------------------------------------
        // 反射之后重新计算这一段距离
        // --------------------------------------

        traveledDistance = 0f;

        Debug.Log(
            $"<color=#FFD700>[BURST REFLECT]</color> " +
            $"old={oldDirection} " +
            $"normal={hit.normal} " +
            $"new={direction} " +
            $"speed={burstSpeed:F1}"
        );
    }

    // ==========================================
    // 第一段开始时的即时水平转向
    // ==========================================

    private void RotateImmediatelyToDirection()
    {
        Vector3 horizontalDirection =
            direction;

        // 镜头/角色的朝向只处理水平 Yaw。
        // 不允许 burst 的 Y 分量把 Player 整体掰歪。
        horizontalDirection.y = 0f;

        if (horizontalDirection.sqrMagnitude <= 0.001f)
            return;

        horizontalDirection.Normalize();

        player.transform.rotation =
            Quaternion.LookRotation(
                horizontalDirection,
                Vector3.up
            );
    }

    // ==========================================
    // 开始反射后的镜头转向
    // ==========================================

    private void BeginReflectionRotation()
    {
        Vector3 horizontalDirection =
            direction;

        horizontalDirection.y = 0f;

        if (horizontalDirection.sqrMagnitude <= 0.001f)
        {
            rotatingToReflectedDirection = false;
            return;
        }

        horizontalDirection.Normalize();

        targetRotation =
            Quaternion.LookRotation(
                horizontalDirection,
                Vector3.up
            );

        rotationTimer = 0f;

        rotatingToReflectedDirection = true;
    }

    // ==========================================
    // 更新反射后的镜头转向
    // ==========================================

    private void UpdateReflectionRotation()
    {
        if (!rotatingToReflectedDirection)
            return;

        if (reflectionTurnDuration <= 0f)
        {
            player.transform.rotation =
                targetRotation;

            rotatingToReflectedDirection = false;
            rotationTimer = 0f;

            return;
        }

        rotationTimer +=
            Time.deltaTime;

        float t =
            Mathf.Clamp01(
                rotationTimer /
                reflectionTurnDuration
            );

        player.transform.rotation =
            Quaternion.Slerp(
                player.transform.rotation,
                targetRotation,
                t
            );

        if (t >= 1f)
        {
            player.transform.rotation =
                targetRotation;

            rotatingToReflectedDirection = false;
            rotationTimer = 0f;
        }
    }

    // ==========================================
    // 第一段结束
    // ==========================================

    // private void EndBurst()
    private void EndBurst(bool hitObstacle = false)
    {
        // --------------------------------------
        // 关键：
        // 速度现在要交给下一状态继承。
        // 这里不能清 momentumVelocity。
        // --------------------------------------

        // preserveVelocityForNextState = true;
        preserveVelocityForNextState = !hitObstacle;

        player.aimIndicator.UnlockDirection();

        if (hitObstacle)
        {
            // SwitchState 会先调用 Exit() 清除爆发动量，再进入 RunState。
            player.StateMachine.SwitchState(player.runState);
            return;
        }

        player.motionData.momentumVelocity *=
            Mathf.Clamp(
                player.moveConfig.firstBurstEndMomentumPercent,
                0f,
                100f
            ) / 100f;

        // 无有效方向时也会调用 EndBurst，只有正常完成距离才保存速度。
        if (traveledDistance >= maxDistance && direction.sqrMagnitude > 0.001f)
            pendingInheritedSpeed = player.motionData.momentumVelocity.magnitude;

        player.burstLandingMomentum.RecordVelocity();

        Debug.Log(
            $"<color=#FF8800>[BURST END]</color> " +
            $"inheritVelocity=" +
            $"{player.motionData.momentumVelocity}"
        );

        player.StateMachine.SwitchState(
            player.burstWindowState
        );
    }

    // ==========================================
    // Exit
    // ==========================================

    public void Exit()
    {
        // --------------------------------------
        // 从 Burst 正常进入 BurstWindow：
        // 保留 momentumVelocity。
        // --------------------------------------

        if (preserveVelocityForNextState)
        {
            return;
        }

        // --------------------------------------
        // 如果不是正常交接，
        // 才允许直接清掉速度。
        // --------------------------------------

        player.burstLandingMomentum.Release();
        player.motionData.momentumVelocity =
            Vector3.zero;
    }
}