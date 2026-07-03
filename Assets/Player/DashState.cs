using UnityEngine;
//冲刺
public class DashState : IPlayerState
{
    private PlayerController player;

    private float dashTimer;
    private Vector3 dashDirection;

    public DashState(PlayerController player)
    {
        this.player = player;
    }

    public void Enter()
    {

        player.runCamera.SetDash();
        player.isDashing = true;
      
        dashTimer = player.dashTime;

        float x = Input.GetAxis("Horizontal");
        float z = Input.GetAxis("Vertical");

        dashDirection = player.transform.right * x + player.transform.forward * z;

        if (dashDirection == Vector3.zero)
        {
            dashDirection = player.transform.forward;
        }

        dashDirection.Normalize();
    }

    public void Update()
    {
        player.motionData.moveVelocity = dashDirection * player.dashSpeed;
        player.motionData.currentSpeed = player.motionData.moveVelocity.magnitude;

        dashTimer -= Time.deltaTime;

        if (dashTimer <= 0)
        {
            player.SwitchToRun();
        }
    }

    public void Exit()
    {
        player.isDashing = false;
        player.isStateLocked = false;
        // 重置速度  防鬼畜
        player.motionData.moveVelocity = Vector3.zero;
        player.runCamera.SetNormal();
       
    }
}