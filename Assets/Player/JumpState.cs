using UnityEngine;
// 抖动不是这个脚本的锅
public class JumpState : IPlayerState
{
    private PlayerController player;

    public JumpState(PlayerController player)
    {
        this.player = player;
    }

    public void Enter()
    {
    // 🔴 只有在地面跳才调用
    if (player.isGrounded)
    {
        player.Jump();
    }
    }

    public void Update()
    {
        float x = Input.GetAxis("Horizontal");
        float z = Input.GetAxis("Vertical");

        Vector3 move = player.transform.right * x + player.transform.forward * z;
        player.Move(move);


                // ===== 空中接墙 → 进入跑墙 =====
        if (!player.isGrounded &&
            player.currentSpeed > 2f &&
            player.wallJumpLockTimer <= 0f &&   // 🔴 加这个
            player.rayDebugger.CheckWall(out Vector3 normal))
            
        {
            Debug.Log("【Jump → WallRun】触发");
            player.SwitchToWallRun();
            return;
        }

        // 落地回到Run
        if (player.isGrounded && player.velocity.y <= 0)
        {
            player.SwitchToRun();
        }
    }

    public void Exit() {}
}