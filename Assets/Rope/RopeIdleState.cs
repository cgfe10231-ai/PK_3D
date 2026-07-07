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
            if (Input.GetMouseButtonDown(1))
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

        Debug.DrawRay(ray.origin, ray.direction * 50f, Color.green);

        RopePoint newTarget = null;

        if (Physics.Raycast(ray, out hit, 50f, rope.player.ropeLayer))
        {
            newTarget = hit.collider.GetComponent<RopePoint>();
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