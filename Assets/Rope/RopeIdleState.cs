using UnityEngine;

public class RopeIdleState : IRopeState
{
    private RopeController rope;

    public  RopePoint currentTarget;
    private float targetLoseTimer;
    private float targetLoseGrace = 0.12f;
    public bool swingRequest;

    public RopeIdleState(RopeController rope)
    {
        this.rope = rope;
    }

    public RopePoint GetTarget()
    {
        return currentTarget;
    }

    public void Enter()
    {
        rope.player.state.ropeOverrideMovement = false;
    }

    public void Update()
    {
        DetectRopePoint();

        if (currentTarget != null)
        {
            if (Input.GetKeyDown(KeyCode.R))
            {
                // ⭐ 只发信号
                rope.swingRequest = true;
            }
        }
    }

    public void Exit()
    {
        // ❗ 不再清高光
        currentTarget = null;
    }

    void DetectRopePoint()
    {
        Ray ray = new Ray(
            rope.player.MainCamera.transform.position,
            rope.player.MainCamera.transform.forward
        );

        RaycastHit hit;

        float distance = rope.currentRope ? rope.currentRope.maxConnectionDistance : 0f;
        Vector3 playerPosition = rope.player.transform.position;
        // Debug.DrawRay(ray.origin, ray.direction * 50f, Color.green);
        Debug.DrawRay(ray.origin, ray.direction * distance, Color.green);

        // 距离超限立即清除旧目标，宽容时间只用于范围内的短暂脱靶。
        if (currentTarget != null &&
            Vector3.Distance(playerPosition, currentTarget.transform.position) > distance)
        {
            currentTarget.SetHighlight(false);
            currentTarget = null;
            targetLoseTimer = 0f;
        }

        RopePoint newTarget = null;

        // if (Physics.Raycast(ray, out hit, 50f, rope.player.ropeLayer))
        if (Physics.Raycast(ray, out hit, distance, rope.player.ropeLayer))
        {
            newTarget = hit.collider.GetComponent<RopePoint>();
            // 射线可能只碰到范围内的碰撞体边缘。
            if (newTarget != null &&
                Vector3.Distance(playerPosition, newTarget.transform.position) > distance)
                newTarget = null;
        }

        if (newTarget != null)
        {
            targetLoseTimer = targetLoseGrace;

            if (newTarget != currentTarget)
            {
                if (currentTarget != null)
                    currentTarget.SetHighlight(false);

                currentTarget = newTarget;

                currentTarget.SetHighlight(true);
            }
        }
        else
        {
            targetLoseTimer -= Time.deltaTime;

            if (targetLoseTimer <= 0f)
            {
                if (currentTarget != null)
                    currentTarget.SetHighlight(false);

                currentTarget = null;
            }
        }
    }
}