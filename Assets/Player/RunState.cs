using UnityEngine;

public class RunState : IPlayerState
{
    private PlayerController player;

    public RunState(PlayerController player)
    {
        this.player = player;
    }

    public void Enter() {}

    public void Update()
{

    // Debug.Log("【当前状态】Run");

    float x = Input.GetAxis("Horizontal");
    float z = Input.GetAxis("Vertical");

    Vector3 move = player.transform.right * x + player.transform.forward * z;
    player.Move(move);

    // ===== 跑墙触发（加在这里）=====
    if (!player.isGrounded &&
        player.currentSpeed > 2f &&
        player.wallJumpLockTimer <= 0f &&
        player.wallRunBufferTimer > 0f&&
        player.jumpToWallRunTimer > 0f
        
        )
    {
        Debug.Log("【缓冲确认 → 进入墙跑】");
        player.SwitchToWallRun();
        return;
    }

    // 跳
// ===== 跳（严格条件版）=====
    if (Input.GetKeyDown(KeyCode.Space) &&   // 🔴 必须是“这一帧按下”
        player.isGrounded &&                // 🔴 必须在地面
        player.CanStand() &&                // 🔴 头顶不能顶住
        !player.isWallRunning)              // 🔴 正在跑墙禁止跳
    {
        player.SwitchToJump();
        return;
    }
    // 滑铲（优先）
    // if (Input.GetKeyDown(KeyCode.LeftControl) && player.currentSpeed > 0.1f)
    // {
    //     player.SwitchToSlide();
    //     return;
    // }

    // 蹲（静止）
    if (Input.GetKey(KeyCode.LeftControl) && player.currentSpeed < 0.1f)
    {
        player.SwitchToCrouch();
        return;
    }

    // 冲刺（最后）
    if (Input.GetKeyDown(KeyCode.LeftShift))
    {
        Debug.Log("【尝试冲刺】isGrounded=" + player.isGrounded + " isDashing=" + player.isDashing + " speed=" + player.currentSpeed);
        player.TryDash();
    }
}

    public void Exit() {}

}
