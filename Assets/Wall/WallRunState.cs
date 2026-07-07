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
        Debug.Log("Enter WallRun");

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
        // Jump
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

        player.sensor.wallNormal = normal;

        if (!player.sensor.CheckWallBelow())
        {
            ExitToJump();
            return;
        }

        //------------------------------------------------
        // Input
        //------------------------------------------------

        Vector2 input = player.inputData.moveInput;

        if (input.sqrMagnitude < 0.01f)
        {
            ExitToRun();
            return;
        }

        Vector3 inputDir =
            player.transform.right * input.x +
            player.transform.forward * input.y;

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
        // Vertical Control
        //------------------------------------------------

        float lookY =
            player.MainCamera.transform.forward.y;

        float vertical =
            lookY *
            player.wallConfig.verticalInfluenceStrength;

        //------------------------------------------------
        // Stick
        //------------------------------------------------

        Vector3 stick =
            -player.sensor.wallNormal *
            player.wallConfig.wallStickForce;

        //------------------------------------------------
        // Move
        //------------------------------------------------

        Vector3 velocity =
            wallForward * player.wallConfig.wallRunSpeed;

        velocity.y = vertical;

        player.motionData.moveVelocity =
            velocity + stick;

        player.motionData.gravityVelocity =
            Vector3.zero;

        //------------------------------------------------
        // Camera
        //------------------------------------------------

        player.cameraController.SetWallRun(
            true,
            player.sensor.wallNormal);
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




        Exit();

        player.SwitchToJump();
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

    player.cameraController.SetWallRun(false,Vector3.zero);
    
    player.runtime.wallRunBufferTimer = 0f;
    }
}