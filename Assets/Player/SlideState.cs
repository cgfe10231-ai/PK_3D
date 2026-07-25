using UnityEngine;
// 滑铲
public class SlideState : IPlayerState
{
    private PlayerController player;

    // 当前滑铲方向
    private Vector3 slideDirection;

    // 当前滑铲速度
    private float slideSpeed;

      // ========= 给镜头读取 =========
    public float Speed01 { get; private set; }
    public float Speed => slideSpeed;

    // 仅用于Debug观察
    private float stateTimer;

    public SlideState(PlayerController player)
    {
        this.player = player;
    }

    public void Enter()
    {
        float x = player.inputData.moveInput.x;
        float z = player.inputData.moveInput.y;

        slideDirection =
            player.transform.right * x +
            player.transform.forward * z;

        if (slideDirection.sqrMagnitude < 0.01f)
            slideDirection = player.transform.forward;

        slideDirection.Normalize();

        // 初始速度
        slideSpeed =
            Mathf.Clamp(
                player.motionData.currentSpeed +
                player.slideConfig.enterBoost,
                0f,
                player.slideConfig.maxSlideSpeed);

// 给镜头的
                Speed01 =
                    slideSpeed /
                    player.slideConfig.maxSlideSpeed;

        player.motionData.momentumVelocity =
            slideDirection * slideSpeed;

        player.SetControllerHeight(
            player.baseHeight *
            player.slideConfig.crouchHeight);

        stateTimer = 0f;

        Debug.Log($"Slide Enter  speed:{slideSpeed}");
    }

    public void Update()
    {
        stateTimer += Time.deltaTime;

        //------------------------------------------------
        // 离开地面，立即结束滑铲
        //------------------------------------------------

        // if (!player.sensor.isGrounded)
        // {
        //     player.SwitchToRun();
        //     return;
        // }

        //------------------------------------------------
        // 跳跃
        //------------------------------------------------
        if (player.inputData.jumpPressed)
        {
            player.SwitchToJump();
            return;
        }

        //------------------------------------------------
        // 输入方向
        //------------------------------------------------
        float x = player.inputData.moveInput.x;
        float z = player.inputData.moveInput.y;

        Vector3 input =
            player.transform.right * x +
            player.transform.forward * z;

        if (input.sqrMagnitude > 0.01f)
        {
            input.Normalize();

            slideDirection =
                Vector3.Slerp(
                    slideDirection,
                    input,
                    player.slideConfig.steerPercent *
                    Time.deltaTime * 60f);

            slideDirection.Normalize();
        }

        //------------------------------------------------
        // 滑铲速度衰减
        //------------------------------------------------
        slideSpeed *= Mathf.Pow(
            player.slideConfig.friction,
            Time.deltaTime * 60f);

// 镜头读取速度player.slideState.Speed01  不用自己算
            Speed01 =
                Mathf.Clamp01(
                    slideSpeed /
                    player.slideConfig.maxSlideSpeed);

        //------------------------------------------------
        // 更新Momentum
        //------------------------------------------------
        player.motionData.momentumVelocity =
            slideDirection * slideSpeed;

        //------------------------------------------------
        // 停止滑铲
        //------------------------------------------------
        if (slideSpeed <= player.slideConfig.stopSpeed)
        {
            player.SwitchToCrouch();
            return;
        }

        Debug.Log(
            $"Slide Speed:{slideSpeed:F2}   Timer:{stateTimer:F2}");
    }

    public void Exit()
    {
        // 清掉滑铲自身控制的动量
        player.motionData.momentumVelocity = Vector3.zero;

        // 清掉微调移动
        player.motionData.moveVelocity = Vector3.zero;

        Speed01 = 0f;

        Debug.Log("Slide Exit");
    }


   
}