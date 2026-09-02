using UnityEngine;

// 第二段弧线爆发
public class SecondBurstState : IPlayerState
{

    private PlayerController player;
    private SecondBezierAim bezierAim;


    private Vector3 startPos;

    private Vector3 endPos;
    private Vector3 burstDirection;

    private float timer;



    [Header("Second Burst")]
    public float distance = 8f;

    public float duration = 0.25f;

    public float arcHeight = 2.5f;



    public SecondBurstState(PlayerController player)
    {
        this.player = player;
        bezierAim =
            player.GetComponent<SecondBezierAim>();
    }

    public void SetDirection(Vector3 dir)
    {
        burstDirection = dir.normalized;
    }


    public void Enter()
    {

        timer = 0f;

        if(bezierAim == null)
        {
            bezierAim =
                player.GetComponent<SecondBezierAim>();
        }


        startPos = player.transform.position;


        endPos =
            startPos +
            burstDirection * distance;

        if(bezierAim == null)
        {
            Debug.LogError(
                "<color=#FF3333><b>[SecondBurst]</b></color> Missing SecondBezierAim on Player."
            );
        }
        else if(!bezierAim.IsComplete)
        {
            Debug.LogWarning(
                "<color=#FFAA00><b>[SecondBurst]</b></color> SecondBezierAim is not complete."
            );
        }

    }



    public void Update()
    {

        timer += Time.deltaTime;


        float t = timer / duration;

        t = Mathf.Clamp01(t);


        // 水平移动
        // Original Lerp + Sin arc logic, kept while testing:
        // Vector3 flatPos =
        //     Vector3.Lerp(startPos, endPos, t);


        // 弧线高度
        // float y =
        //     Mathf.Sin(t * Mathf.PI) * arcHeight;


        // Vector3 targetPos =
        //     flatPos + Vector3.up * y;

        if(bezierAim == null)
        {
            return;
        }

        Vector3 targetPos =
            bezierAim.Evaluate(t);

        Vector3 direction =
            bezierAim.GetDirection(t);

        if(direction.sqrMagnitude > 0.0001f)
        {
            // Original full 3D rotation:
            // player.transform.rotation =
            //     Quaternion.LookRotation(
            //         direction,
            //         Vector3.up
            //     );

            Vector3 flatDirection =
                Vector3.ProjectOnPlane(
                    direction,
                    Vector3.up
                );

            if(flatDirection.sqrMagnitude <= 0.0001f)
            {
                flatDirection =
                    player.transform.forward;
            }

            player.transform.rotation =
                Quaternion.LookRotation(
                    flatDirection.normalized,
                    Vector3.up
                );
        }


        // CharacterController 需要 Move
        Vector3 delta =
            targetPos - player.transform.position;


        player.controller.Move(delta);


        // 结束
        if(t >= 1f)
        {
            player.StateMachine.SwitchState(
                player.runState
            );
        }

    }



    public void Exit()
    {

    }

}
