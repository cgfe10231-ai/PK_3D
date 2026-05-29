using UnityEngine;
// 抖动不是这个脚本的锅

public class CrouchState : IPlayerState
{
    private PlayerController player;

    private float originalHeight;
    private Vector3 originalCenter;

    private float crouchHeightMultiplier = 0.5f;

    public CrouchState(PlayerController player)
    {
        this.player = player;
    }

    public void Enter()
    {
       originalHeight = player.baseHeight; // ✅ 必须用 baseHeight
       player.SetControllerHeight(originalHeight * crouchHeightMultiplier);

    }

    public void Update()
    {
        // 移动（不减速！你要求的）
        float x = Input.GetAxis("Horizontal");
        float z = Input.GetAxis("Vertical");

        Vector3 move = player.transform.right * x + player.transform.forward * z;
        player.Move(move);

        // 松手就起身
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
        player.SetControllerHeight(player.baseHeight);
    }
}