using UnityEngine;
// 滑铲
public class SlideState : IPlayerState
{
    private PlayerController player;
    private Vector3 slideDirection;
    private float currentSlideSpeed;
    private RaycastHit hit;

    [Header("进阶滑铲物理参数")]
    public float initialBoost = 5f;       // 起步爆发速度（叠加到当前速度上）
    public float slideFriction = 0.98f;   // 基础摩擦力衰减系数（每帧乘以该系数，越接近1滑得越远）
    public float minSlideSpeed = 2f;      // 保底滑行速度，低于此速度滑铲结束

    public SlideState(PlayerController player)
    {
        this.player = player;
    }

    public void Enter()
    {
        // 1. 获取输入方向，若无输入则默认角色正前方
        float x = player.inputData.moveInput.x;
        float z = player.inputData.moveInput.y;
        Vector3 inputDir = player.transform.right * x + player.transform.forward * z;
        slideDirection = inputDir.magnitude < 0.1f ? player.transform.forward : inputDir.normalized;

        // 2. 核心：爆发速度模型 —— 获取角色进入滑铲前的实际运动速度，并加上初始爆发冲量
        float enterSpeed = player.motionData.currentVelocity.magnitude;
        currentSlideSpeed = Mathf.Max(enterSpeed, player.moveConfig.speed) + initialBoost;

        // 3. 视觉与碰撞体高度压缩
        // player.SetControllerHeight(player.baseHeight * 0.5f);

        player.controller.height = player.baseHeight * 0.5f;

player.controller.center =
new Vector3(
    player.controller.center.x,
    player.baseCenterY - (player.baseHeight - player.baseHeight * 0.5f) * 0.5f,
    player.controller.center.z
);

        // 平滑拉大 FOV (建议由控制器统一接管，此处仅做触发)
        player.runCamera.SetSlide();
    }

    public void Update()
    {
        // A. 空中中断：滑铲中起跳
        if (player.inputData.jumpPressed)
        {
            player.SwitchToJump();
            return;
        }

        // B. 主动取消滑铲：松开下蹲键（且上方空间允许站立）
        if (!player.inputData.crouchHeld)
        {
            TryExitToStand();
            return;
        }


        if (Physics.Raycast(player.transform.position, Vector3.down, out hit, 2f))
        {
            
            Vector3 slopeDir = Vector3.ProjectOnPlane(slideDirection, hit.normal).normalized;
            float slopeFactor = Vector3.Dot(slopeDir, Vector3.down); // 下坡为正，上坡为负

            // 1. 斜坡对速度的影响（下坡重力加速，上坡阻力减速）
            if (slopeFactor > 0)
                currentSlideSpeed += slopeFactor * 12f * Time.deltaTime;
            else
                currentSlideSpeed += slopeFactor * 20f * Time.deltaTime; // 上坡减速极快

         
            // 随着时间流逝，速度按比例衰减，使其拥有丝滑的长距离滑行衰减感
            currentSlideSpeed *= Mathf.Pow(slideFriction, Time.deltaTime * 60f);

            // 3. 速度截断保底
            currentSlideSpeed = Mathf.Max(currentSlideSpeed, minSlideSpeed);

            // 4. 位移执行
            player.motionData.moveVelocity = slopeDir * currentSlideSpeed;
            player.motionData.gravityVelocity.y = 0f;
        }

        // E. 自然结束判定：速度衰减到保底值，或者撞墙停下
        if (currentSlideSpeed <= minSlideSpeed || player.controller.velocity.magnitude < 0.1f)
        {
            // 速度耗尽，平滑降级为普通的蹲伏状态
            player.SwitchToCrouch();
        }
    }

    private void TryExitToStand()
    {
        if (player.sensor.CanStand(player.baseHeight, player.sensor.groundMask))
            player.SwitchToRun();
        else
            player.SwitchToCrouch();
    }

    public void Exit()
    {
        // 重置速度防鬼畜
        player.motionData.moveVelocity = Vector3.zero;
        player.runCamera.SetNormal();
        player.StartCoroutine(SmoothStand());
    }

    private System.Collections.IEnumerator SmoothStand()
    {
        float t = 0f;
        float duration = 0.15f;
        float startH = player.controller.height;
        float targetH = player.baseHeight;

        while (t < duration)
        {
            t += Time.deltaTime;
            float k = t / duration;
            k = k * k * (3f - 2f * k);
            float h = Mathf.Lerp(startH, targetH, k);
            // player.SetControllerHeight(h);
            player.controller.height = h;

player.controller.center =
new Vector3(
    player.controller.center.x,
    player.baseCenterY - (player.baseHeight - h) * 0.5f,
    player.controller.center.z
);

            yield return null;
        }
        // player.SetControllerHeight(targetH);

player.controller.height = targetH;

player.controller.center =
new Vector3(
    player.controller.center.x,
    player.baseCenterY,
    player.controller.center.z
);

    }
}