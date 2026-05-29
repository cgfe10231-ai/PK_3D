using UnityEngine;

public class WallRunState : IPlayerState
{
    private PlayerController player;

    public WallRunState(PlayerController player)
    {
        this.player = player;
    }

    public void Enter()
    {
        Debug.Log("进入墙跑");
        player.isWallRunning = true;
        player.cameraController.SetWallRun(true, player.wallNormal);

        // 进入墙跑时清掉向下速度
        if (player.velocity.y < 0)
            player.velocity.y = 0f;
    }

    public void Update()
    {


         player.cameraController.SetWallRun(true, player.wallNormal);
        // ===== 0. 跳跃输入 =====
        if (Input.GetKeyDown(KeyCode.Space))
        {
            Debug.Log("墙跳触发");

            player.wallJumpLockTimer = player.wallJumpLockTime;

            // ===== 计算墙方向 =====
            Vector3 jumpWallForward = Vector3.Cross(player.wallNormal, Vector3.up);

            if (Vector3.Dot(jumpWallForward, player.transform.forward) < 0)
                jumpWallForward = -jumpWallForward;

            // ===== 三方向混合（可调参数）=====
            Vector3 jumpDir =
                player.wallNormal * player.wallJumpNormalForce +
                Vector3.up * player.wallJumpUpForce +
                jumpWallForward * player.wallJumpForwardForce;

            // ===== 动量混合（核心手感）=====
            player.velocity =
                player.velocity * player.wallJumpMomentumKeep +
                jumpDir.normalized * player.wallJumpStrength;

            ExitClean();
            player.SwitchToJump();
            return;
        }

        // ===== 1. 墙检测 =====
        if (!player.rayDebugger.CheckWall(out Vector3 normal))
        {
            ExitClean();
            player.SwitchToJump();
            return;
        }

        player.wallNormal = normal;

        // ===== 2. 脚底检测 =====
        if (!player.CheckWallBelow())
        {
            ExitClean();
            player.SwitchToJump();
            return;
        }

        // ===== 3. 速度检测 =====
        if (player.currentSpeed < 2f)
        {
            ExitClean();
            player.SwitchToRun();
            return;
        }

        // ===== 4. 沿墙方向 =====
        Vector3 forward = player.playerCamera.transform.forward;
        forward.y = 0;
        forward.Normalize();

        Vector3 wallForward = Vector3.Cross(player.wallNormal, Vector3.up);

        if (Vector3.Dot(wallForward, forward) < 0)
            wallForward = -wallForward;

        // ===== 5. 上下控制 =====
        float lookY = player.playerCamera.transform.forward.y;
        float vertical = Mathf.Clamp(lookY * player.verticalInfluenceStrength, -3f, 3f);

        // ===== 6. 最终移动 =====
        Vector3 move = wallForward * player.wallRunSpeed + Vector3.up * vertical;

        // 吸附墙体
        Vector3 stick = -player.wallNormal * player.wallStickForce;

        Vector3 finalMove = move + stick;

        player.controller.Move(finalMove * Time.deltaTime);

        // ===== 7. 控制Y速度 =====
        if (player.velocity.y <= 0)
        {
            player.velocity.y = player.wallGravity;
        }
    }

    void ExitClean()
    {

         player.cameraController.SetWallRun(false, Vector3.zero);
        player.isWallRunning = false;
        player.isStateLocked = false;

        // 清水平速度，避免乱飘
        player.velocity.x = 0f;
        player.velocity.z = 0f;
    }

    public void Exit()
    {
        player.isWallRunning = false;

         // ✅ 必须在这里关
        if (player.cameraController != null)
        {
            player.cameraController.SetWallRun(false, Vector3.zero);
        }

    }  
}