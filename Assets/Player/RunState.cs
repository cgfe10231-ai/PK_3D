using UnityEngine;

public class RunState : IPlayerState
{
    private PlayerController player;

    public RunState(PlayerController player)
    {
        this.player = player;
    }

    public void Enter() 
    {
#if UNITY_EDITOR // TASK08
        Task08Trace.Log(player, "RunState.Enter");
#endif // TASK08
        Debug.Log("<color=green>进入跑步</color>");

        if(player.sensor.isHeadBlocked)
        {
            player.SwitchToCrouch();
            return;
        }

          player.runCamera.SetNormal();
#if UNITY_EDITOR // TASK08
        Task08Trace.Log(player, "RunState.AfterSetNormal");
#endif // TASK08
    }

    public void Update()
    {
        float x = player.inputData.moveInput.x;
        float z = player.inputData.moveInput.y;

        Vector3 move = player.transform.right * x + player.transform.forward * z;

        // 写入运动数据库
        player.motionData.moveVelocity = move * player.moveConfig.speed;
        player.motionData.currentSpeed = player.motionData.moveVelocity.magnitude;

        // ===== 跑墙触发 =====
        if (!player.sensor.isGrounded &&
            player.motionData.currentSpeed > 2f &&
            player.runtime.wallJumpLockTimer <= 0f &&
            player.runtime.wallRunBufferTimer > 0f &&
            player.runtime.jumpToWallRunTimer > 0f)
        {
            player.SwitchToWallRun();
            return;
        }

        // ===== 跳 =====
        if (player.inputData.jumpPressed &&
            player.sensor.isGrounded &&
            player.sensor.CanStand(nameof(RunState)) &&
            !player.state.isWallRunning  &&   player.runtime.jumpBufferCounter > 0f)
        {
            player.SwitchToJump();
            return;
        }

        // 滑铲
        if(player.inputData.crouchPressed &&
        player.motionData.currentSpeed > 3f)
        {
            player.SwitchToSlide();
            return;
        }

//  // ===== 蹲（静止） =====
        if (player.inputData.crouchHeld && player.motionData.currentSpeed < 0.1f)
        {
           player.SwitchToCrouch();
            return;
        }




        // 冲刺
        if (player.inputData.dashPressed)
        {
            player.TryDash();
        }
    }

    public void Exit() 
    {

    }
}
