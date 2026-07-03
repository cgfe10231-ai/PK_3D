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
        Debug.Log("Enter Run");
          player.runCamera.SetNormal();
    }

    public void Update()
    {
        float x = player.inputData.moveInput.x;
        float z = player.inputData.moveInput.y;

        Vector3 move = player.transform.right * x + player.transform.forward * z;

        // 写入运动数据库
        player.motionData.moveVelocity = move * player.speed;
        player.motionData.currentSpeed = player.motionData.moveVelocity.magnitude;

        // ===== 跑墙触发 =====
        if (!player.sensor.isGrounded &&
            player.motionData.currentSpeed > 2f &&
            player.wallJumpLockTimer <= 0f &&
            player.wallRunBufferTimer > 0f &&
            player.jumpToWallRunTimer > 0f)
        {
            player.SwitchToWallRun();
            return;
        }

        // ===== 跳 =====
        if (player.inputData.jumpPressed &&
            player.sensor.isGrounded &&
            player.sensor.CanStand(player.baseHeight, player.groundMask) &&
            !player.isWallRunning)
        {
            player.SwitchToJump();
            return;
        }

        // ===== 蹲（静止） =====
        if (player.inputData.crouchHeld && player.motionData.currentSpeed < 0.1f)
        {
       
            player.SwitchToCrouch();
            return;
        }

        // 冲刺
        if (player.inputData.dashPressed)
        {
            // Debug.Log($"[RunState] 尝试冲刺 | isGrounded={player.isGrounded} isDashing={player.isDashing} speed={player.motionData.currentSpeed}");
            player.TryDash();
        }
    }

    public void Exit() 
    {

    }
}