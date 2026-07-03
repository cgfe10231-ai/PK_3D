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

        player.isWallRunning = true;

        player.cameraController.SetWallRun(
            true,
            player.sensor.wallNormal);

        // 进入墙跑清掉下落速度
        player.motionData.gravityVelocity = Vector3.zero;

        // 墙跑期间不用 PlayerMotor 重力
        player.motionData.useGravity = false;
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
            player.verticalInfluenceStrength;

        //------------------------------------------------
        // Stick
        //------------------------------------------------

        Vector3 stick =
            -player.sensor.wallNormal *
            player.wallStickForce;

        //------------------------------------------------
        // Move
        //------------------------------------------------

        Vector3 velocity =
            wallForward * player.wallRunSpeed;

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
        player.wallJumpLockTimer =
            player.wallJumpLockTime;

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
            player.wallJumpNormalForce +

            Vector3.up *
            player.wallJumpUpForce +

            wallForward *
            player.wallJumpForwardForce;

        player.motionData.momentumVelocity =
            player.motionData.momentumVelocity *
            player.wallJumpMomentumKeep +

            jumpDir.normalized *
            player.wallJumpStrength;

        Exit();

        player.SwitchToJump();
    }

    //----------------------------------------------------
    // Exit
    //----------------------------------------------------

    private void ExitToJump()
    {
        Exit();

        player.SwitchToJump();
    }

    private void ExitToRun()
    {
        Exit();

        player.SwitchToRun();
    }

    public void Exit()
    {
        player.isWallRunning = false;

        player.motionData.useGravity = true;

        player.cameraController.SetWallRun(
            false,
            Vector3.zero);
    }
}