using UnityEngine;
// 抖动不是这个脚本的锅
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
        // Debug.Log("Dash中："+dashTimer);
        player.controller.Move(dashDirection * player.dashSpeed * Time.deltaTime);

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
       
    }
}