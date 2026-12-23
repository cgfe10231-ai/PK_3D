using UnityEngine;

public class WallRunState : IPlayerState
{

    [Header("Tunnel Exit")]
    public float tunnelPushOutForce = 4f;
    public float tunnelRadialForce = 12f;

    public float tunnelPushDistance = 0.45f;

    public float tunnelUpForce = 0f;

    private PlayerController player;
  
    private Vector3 lastWallNormal;
  
    

    public WallRunState(PlayerController player)
    {
        this.player = player;
    }


    private bool IsCurvedSurface(Vector3 currentNormal)
    {
        float angle =
            Vector3.Angle(
                lastWallNormal,
                currentNormal);

        Debug.Log("<color=yellow>[State]</color> 当前墙面法线变化角度：" + angle);

        // 如果这里在一瞬间频繁交替打印极高和极低的角度，说明临界点在抖动
        Debug.Log($"<color=cyan>[State Oscillation Test]</color> 帧率/间隔法线夹角: {angle:F2} | 当前判定为曲面: {angle > 1f}");
      
        lastWallNormal = currentNormal;

        // 每帧法线变化超过这个角度
        // 认为进入连续曲面
        return angle > 1f;

    }

    public void Enter()
    {
        Debug.Log("Enter WallRun");
Debug.Log("<color=yellow>[State]</color> 成功进入新墙的 WallRunState！");


        lastWallNormal =
        player.sensor.wallNormal;

       
        player.state.isWallRunning = true;

        player.cameraController.SetWallRun(
            true,
            player.sensor.wallNormal);

        // 进入墙跑清掉下落速度
        player.motionData.gravityVelocity = Vector3.zero;
        player.motionData.momentumVelocity = Vector3.zero;

        // 墙跑期间不用 PlayerMotor 重力
        player.motionData.useGravity = false;

        player.runtime.wallRunBufferTimer = 0f;
        player.runtime.jumpToWallRunTimer = 0f;

        
    }

    public void Update()
    {
        
    //------------------------------------------------
        // Wall Jump Input
        //------------------------------------------------

        if (player.inputData.jumpPressed)
        {

            WallJump();
            return;
        }


        //------------------------------------------------
        // Wall Detect
        //------------------------------------------------
        if (!player.rayDebugger.CheckWall(out Vector3 normal))
        {
            ExitToJump();
            return;
        }

            bool curved =
        IsCurvedSurface(normal);

        //------------------------------------------------
        // Tunnel Top Exit
        //------------------------------------------------

        TunnelZone tunnel =
            player.rayDebugger.currentHit.collider?
            .GetComponent<TunnelZone>();

            if (player.rayDebugger.currentHit.collider != null)
{
    Debug.Log($"<color=orange>[Tunnel Check]</color> 当前射线打中的物体: {player.rayDebugger.currentHit.collider.name} | 是否带TunnelZone: {tunnel != null}");
}

        if (tunnel != null  && tunnel.enableTopExit )
        {
            Vector3 radial =
                (player.transform.position - tunnel.center.position)
                .normalized;
                Debug.Log($"<color=orange>[Tunnel Check]</color> 当前 radial.y: {radial.y:F2} | 设定的 exitDot: {tunnel.exitDot}");

            // 只有曲面顶部才触发径向弹出
            if (radial.y > tunnel.exitDot)
            {
                ExitTunnel(radial);
                return;
            }
        }

        // ------------------------------------------------

        player.sensor.wallNormal =
            Vector3.Slerp(
                player.sensor.wallNormal,
                normal,
                Time.deltaTime * 30f).normalized;

        if (!player.sensor.CheckWallBelow())
        {
            ExitToJump();
            return;
        }


        //------------------------------------------------
        // Input
        //------------------------------------------------
        Vector2 input = player.inputData.moveInput;

        if (input.y < 0.1f)
        {
            ExitToRun();
            return;
        }

        Vector3 camForward =
            player.MainCamera.transform.forward;
        camForward.y = 0f;
        camForward.Normalize();

        Vector3 camRight =
            player.MainCamera.transform.right;
        camRight.y = 0f;
        camRight.Normalize();

        Vector3 inputDir =
            camRight * input.x +
            camForward * input.y;

        inputDir.Normalize();

        //------------------------------------------------
        // Wall Forward
        //------------------------------------------------
        Vector3 wallForward =
            Vector3.Cross(
                player.sensor.wallNormal,
                Vector3.up);

        if (Vector3.Dot(
            wallForward,
            inputDir) < 0)
        {
            wallForward = -wallForward;
        }

        //------------------------------------------------
        // Move
        //------------------------------------------------
        // float currentSpeed =
        //     Mathf.Max(
        //         player.motionData.currentSpeed,
        //         player.wallConfig.wallRunSpeed);
        // float currentSpeed = player.wallConfig.wallRunSpeed;

        float currentSpeed;

        // if(IsCurvedSurface(player.sensor.wallNormal))
        if(curved)
        {
            currentSpeed =
                Mathf.Max(
                    player.motionData.currentSpeed,
                    player.wallConfig.wallRunSpeed);
        }
        else
        {
            currentSpeed =
                player.wallConfig.wallRunSpeed;
        }


        Vector3 velocity =
            wallForward * currentSpeed;

        float lookY =
            player.MainCamera.transform.forward.y;

        velocity.y =
            lookY *
            player.wallConfig.verticalInfluenceStrength;

        Vector3 stick =
            -player.sensor.wallNormal *
            player.wallConfig.wallStickForce;


        player.motionData.moveVelocity =
            velocity + stick;

        player.motionData.gravityVelocity =
            Vector3.zero;

     
    }

    //----------------------------------------------------
    // Wall Jump
    //----------------------------------------------------
    private void WallJump()
    {
        player.runtime.wallJumpLockTimer =
            player.wallConfig.wallJumpLockTime;

        Vector3 wallForward =
            Vector3.Cross(
                player.sensor.wallNormal,
                Vector3.up);

        if (Vector3.Dot(
            wallForward,
            player.transform.forward) < 0)
        {
            wallForward = -wallForward;
        }

        Vector3 jumpDir =
            player.sensor.wallNormal *
            player.wallConfig.wallJumpNormalForce +

            Vector3.up *  
            player.wallConfig.wallJumpUpForce +

            wallForward *
            player.wallConfig.wallJumpForwardForce;

        player.motionData.momentumVelocity =
            jumpDir.normalized *
            player.wallConfig.wallJumpStrength;

            Debug.Log("<color=green>[State Debug]</color> WallJump 计算完毕，即将调用 Exit() 并切入 SwitchToJump()");

        Exit();

        player.SwitchToJump();

// 【新增 Debug 3】确认 SwitchToJump 已经执行
        Debug.Log("<color=yellow>[State Debug]</color> 已成功执行 player.SwitchToJump()！");

    }

    //----------------------------------------------------
    // Exit
    //----------------------------------------------------
    private void ExitToJump()
    {
        player.SwitchToJump();
    }

    private void ExitToRun()
    {
        player.SwitchToRun();
    }

    public void Exit()
    {
        player.state.isWallRunning = false;
        player.motionData.useGravity = true;
        player.cameraController.SetWallRun(false, Vector3.zero);
        player.runtime.wallRunBufferTimer = 0f;
    }


//----------------------------------------------------
// Tunnel Exit
//----------------------------------------------------

private void ExitTunnel(Vector3 radial)
{
    //------------------------------------------------
    // 清空墙跑速度
    //------------------------------------------------

    player.motionData.moveVelocity = Vector3.zero;
    player.motionData.gravityVelocity = Vector3.zero;


    //------------------------------------------------
    // 第一阶段：脱离墙面
    //------------------------------------------------

    Vector3 breakForce =
        radial * tunnelPushOutForce;


    //------------------------------------------------
    // 第二阶段：径向弹射
    //------------------------------------------------

    Vector3 launchForce =
        radial * tunnelRadialForce;


    if (tunnelUpForce > 0f)
    {
        launchForce +=
            Vector3.up * tunnelUpForce;
    }


    //------------------------------------------------
    // 合成
    //------------------------------------------------

    player.motionData.momentumVelocity =
        breakForce +
        launchForce;

// 【排查点 2：确认到底有没有给力】
    Debug.Log($"<color=magenta>[Tunnel Exit Debug]</color> 触发顶部弹射！弹射方向(radial): {radial} | 最终赋予的 momentumVelocity: {player.motionData.momentumVelocity} | Magnitude: {player.motionData.momentumVelocity.magnitude}");
    //------------------------------------------------
    // 防止胶囊体继续卡在墙面
    //------------------------------------------------

    RopeRuntimeTrace.PositionWrite("WallRunState.Before", player.transform.position);
    player.transform.position +=
        radial * tunnelPushDistance;
    RopeRuntimeTrace.PositionWrite("WallRunState.After", player.transform.position);


    //------------------------------------------------
    // 锁墙跑
    //------------------------------------------------

    player.runtime.wallJumpLockTimer = 0.15f;


    player.motionData.useGravity = true;


    Exit();

    player.SwitchToJump();
}

}