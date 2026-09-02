
using UnityEngine;
public class JumpState : IPlayerState
{
    private PlayerController player;

    public JumpState(PlayerController player)
    {
        this.player = player;
    }

    public void Enter()
    {
     
        if (player.sensor.isGrounded  && !player.sensor.isHeadBlocked)
        {
            player.motionData.gravityVelocity.y =
                player.moveConfig.jumpForce;

// 消费buffer
            player.runtime.jumpBufferCounter = 0;
            player.runtime.coyoteCounter = 0;
        }

    }

    public void Update()
    {

        float x = player.inputData.moveInput.x;
        float z = player.inputData.moveInput.y;

        Vector3 move = player.transform.right * x + player.transform.forward * z;

        
        player.motionData.moveVelocity = move * player.moveConfig.speed;
        player.motionData.currentSpeed = player.motionData.moveVelocity.magnitude;

        // 2. 监测竖直方向是否在移动
        // 记录此时的 Y 轴速度，判断是否处于上升或下落阶段
        float verticalVelocity = player.motionData.gravityVelocity.y;
        if (Mathf.Abs(verticalVelocity) > 0.01f)
        {
            // Debug.Log($"<color=lime>【Movement】竖直方向移动中: {verticalVelocity:F2} m/s</color>");
        }

        // ===== 空中接墙 → 进入跑墙 =====
        if (!player.sensor.isGrounded &&
            player.motionData.currentSpeed > 2f &&
            player.runtime.wallJumpLockTimer <= 0f &&
            player.rayDebugger.CheckWall(out Vector3 normal))
            
        {
            Debug.Log("<color=orange>【Jump → WallRun】触发</color>");
            player.SwitchToWallRun();
            return;
        }


          if(!player.sensor.isGrounded)
    {

        if(player.inputData.momentumPressed)
        {

            // if(!player.momentumCharge.IsFull)
            //     return;


        if(player.momentumCharge.IsCoolingDown)
            return;



            player.StateMachine.SwitchState(
                player.momentumAimState
            );

            return;
        }

    }


        // 落地回到Run
        if (player.sensor.isGrounded && player.motionData.gravityVelocity.y <= 0)
        {
            Debug.Log("<color=red>>> 退出状态: [JumpState]</color>");

            player.SwitchToRun();
        }
    }

    public void Exit() {}
}