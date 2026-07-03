using UnityEngine;
// 抖动不是这个脚本的锅

public class CrouchState : IPlayerState
{
    private PlayerController player;

    private float originalHeight;
    private float crouchHeightMultiplier = 0.5f;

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

        targetHeight = player.baseHeight * 0.5f;
        currentHeight = player.controller.height;

        // player.controller.height = CrouchHeight;
        // player.controller.center = new Vector3(0f, CrouchHeight * 0.5f, 0f);


    }

    public void Update()
    {


        currentHeight = Mathf.MoveTowards( currentHeight, targetHeight, crouchSpeed * Time.deltaTime);
        player.SetControllerHeight(currentHeight);


        Debug.Log("<color=cyan>Crouch Update</color>");
        // // 移动（不减速！你要求的）
        float x = Input.GetAxis("Horizontal");
        float z = Input.GetAxis("Vertical");

        Vector3 move = player.transform.right * x + player.transform.forward * z;

        // 这俩一起的  不可拆  第二行是主动更新速度
        player.motionData.moveVelocity = move * player.speed;
        player.motionData.currentSpeed =  player.motionData.moveVelocity.magnitude;

        // 松手就起身
        Debug.Log(
    $"isCrouchingInput = {player.isCrouchingInput}"
);

        if (!player.isCrouchingInput)
        {
            player.SwitchToRun();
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

        Debug.Log($@"Exit Crouch
        Height={player.controller.height}
        Center={player.controller.center}");


        // player.controller.height = player.baseHeight;
        // player.controller.center = new Vector3( 0f, player.baseHeight * 0.5f, 0f);
        player.SetControllerHeight(player.baseHeight);
    }

}