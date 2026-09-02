using UnityEngine;

// 时间流逝脚本  不准碰速度
public class MomentumAimState : IPlayerState
{

    private PlayerController player;
    private float aimTimer;
    public float maxAimTime = 2f;


    public MomentumAimState(PlayerController player)
    {
        this.player = player;
    }



    public void Enter()
    {

      if(player.aimIndicator == null)
    {
        Debug.LogError(
            "MomentumAimState: aimIndicator没有绑定"
        );

        return;
    }


    player.aimIndicator.StartAim();

    Time.timeScale = 0.2f;
    }



    public void Update()
    {


        aimTimer += Time.unscaledDeltaTime;
        if(aimTimer >= maxAimTime)
        {
            player.StateMachine.SwitchState(
                player.runState
            );

            return;
        }

        // 落地，取消瞄准
    if(player.sensor.isGrounded)
    {
        player.StateMachine.SwitchState(
            player.runState
        );

        return;
    }


        // 松开右键

        if(player.inputData.momentumReleased)
        {

            Vector3 dir =
                player.aimIndicator.GetDirection();


            player.aimIndicator.LockDirection();


            // 恢复时间

            Time.timeScale = 1f;


            player.aimIndicator.StopAim();



            player.momentumBurstState.SetDirection(dir);

            player.momentumCharge.Consume();

            player.StateMachine.SwitchState(
                player.momentumBurstState
            );

        }

    }


    public void Exit()
    {

        Time.timeScale = 1f;
        player.aimIndicator.StopAim();

    }

}