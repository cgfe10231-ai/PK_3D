using UnityEngine;
// 蹲下

public class CrouchState : IPlayerState
{
    private PlayerController player;
    private float targetHeight;
    private float currentHeight;
    public  float CrouchHeight;
    private float crouchSpeed = 12f;


    public CrouchState(PlayerController player)
    {
        this.player = player;
    }

    public void Enter()
    {
        // targetHeight = player.baseHeight * 0.5f;
        // currentHeight = player.controller.height;

    }

    public void Update()
    {

        // // 移动（不减速！你要求的）
        float x = player.inputData.moveInput.x;
        float z = player.inputData.moveInput.y;

        Vector3 move = player.transform.right * x + player.transform.forward * z;

        // 这俩一起的  不可拆  第二行是主动更新速度
        player.motionData.moveVelocity = move * player.moveConfig.speed;
        player.motionData.currentSpeed =  player.motionData.moveVelocity.magnitude;

        // 松手就起身

        if (!player.state.isCrouchingInput)
        {
            // Debug.Log("Before CanStand " + player.transform.position);

            bool canStand = player.sensor.CanStand(nameof(CrouchState));

            // Debug.Log("After CanStand " + player.transform.position);

            if (!canStand)
            {
                return;
            }

            player.SwitchToRun();
            return;
        }

        // 可以冲刺
        if (Input.GetKeyDown(KeyCode.LeftShift))
        {
            player.SwitchToDash();
        }

        // 可以跳（可选）
        if (Input.GetKeyDown(KeyCode.Space))
        {
            player.SwitchToJump();
        }
    }

    public void Exit()
    {
       
    }

}
