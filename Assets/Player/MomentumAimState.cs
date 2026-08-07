using UnityEngine;

// 时间流逝脚本  不准碰速度
public class MomentumAimState : IPlayerState
{

    private PlayerController player;


    public MomentumAimState(PlayerController player)
    {
        this.player = player;
    }



    public void Enter()
    {

        // 时间减缓
        Time.timeScale = 0.2f;


        player.aimIndicator.StartAim();

    }



    public void Update()
    {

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


            player.StateMachine.SwitchState(
                player.momentumBurstState
            );

        }

    }



    public void Exit()
    {

        Time.timeScale = 1f;

    }

}