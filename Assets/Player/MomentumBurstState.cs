using UnityEngine;

// 动量爆发状态
public class MomentumBurstState : IPlayerState
{
    private PlayerController player;

    private Vector3 direction;
    private float traveledDistance;

    public float maxDistance = 20f;
    public float burstSpeed = 45f;

    public MomentumBurstState(PlayerController player)
    {
        this.player = player;
    }

    public void SetDirection(Vector3 dir)
    {
        direction = dir.normalized;
    }

    public void Enter()
    {
        traveledDistance = 0f;

        player.motionData.momentumVelocity =
            direction * burstSpeed;

        Debug.Log(
            $"<color=#00FF88>[BURST START]</color> " +
            $"dir={direction} speed={burstSpeed:F1}"
        );

        RotateToDirection();
    }

    public void Update()
    {
        float moveDistance =
            burstSpeed * Time.deltaTime;

        // ==============================
        // 预测下一步
        // ==============================

        bool hitSomething = Physics.SphereCast(
            player.transform.position,
            player.controller.radius,
            direction,
            out RaycastHit hit,
            moveDistance + 0.1f,
            ~0,
            QueryTriggerInteraction.Ignore
        );

        if(hitSomething)
        {
            MomentumAnchor anchor =
                hit.collider.GetComponentInParent<MomentumAnchor>();

            if(anchor != null)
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

            EndBurst();
            return;
        }

        // ==============================
        // 没撞到
        // ==============================

        traveledDistance += moveDistance;

        player.motionData.momentumVelocity =
            direction * burstSpeed;

        if(traveledDistance >= maxDistance)
        {
            EndBurst();
        }
    }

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

        // Scene View 反射可视化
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

        direction =
            reflectedDirection;

        burstSpeed =
            Mathf.Min(
                burstSpeed * anchor.speedMultiplier,
                80f
            );

        player.motionData.momentumVelocity =
            direction * burstSpeed;

        RotateToDirection();

        traveledDistance = 0f;

        Debug.Log(
            $"<color=#FFD700>[BURST REFLECT]</color> " +
            $"old={oldDirection} " +
            $"normal={hit.normal} " +
            $"new={direction} " +
            $"speed={burstSpeed:F1}"
        );
    }

    private void RotateToDirection()
    {
        if(direction.sqrMagnitude <= 0.001f)
            return;

        player.transform.rotation =
            Quaternion.LookRotation(
                direction,
                Vector3.up
            );
    }

    private void EndBurst()
    {
        player.motionData.momentumVelocity =
            Vector3.zero;

        player.aimIndicator.UnlockDirection();

        Debug.Log(
            "<color=#FF8800>[BURST END]</color>"
        );

        player.StateMachine.SwitchState(
            player.burstWindowState
        );
    }

    public void Exit()
    {
        player.motionData.momentumVelocity =
            Vector3.zero;
    }
}