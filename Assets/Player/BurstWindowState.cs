using UnityEngine;

// MomentumBurstState
//        ↓
// BurstWindowState
//
// BurstWindowState 负责二段触发窗口：
// 1. 开始 0.25 秒计时
// 2. 等待第二次右键
// 3. 第二次右键成功 → 进入 SecondBurstOverlay
// 4. 超时 → runState
//
// 注意：
// 第二次右键成功后，立即切离本状态。
// 因此计时在进入第二段后自动结束。

public class BurstWindowState : IPlayerState
{
    private PlayerController player;

    private float timer;
    private bool blockedPress;

    public float windowTime = 0.5f;


    public BurstWindowState(PlayerController player)
    {
        this.player = player;
    }


    public void Enter()
    {
        timer = 0f;
        blockedPress = false;
    }


    public void Update()
    {

        if (player == null)
            return;

        // if (player.burstLandingMomentum.TryLand())
        if (player.burstLandingMomentum.TryConfirmLanding())
        {
            player.StateMachine.SwitchState(player.runState);
            return;
        }


        // =====================================
        // 先计时
        // =====================================

        timer += Time.deltaTime;


        // =====================================
        // 超时
        // =====================================
        //
        // 超时以后，本帧不允许再进入二段
        // =====================================

        if (timer >= windowTime)
        {
            Debug.Log(
                "<color=#FF8800>" +
                "[BURST WINDOW TIMEOUT]" +
                "</color>"
            );


            player.StateMachine.SwitchState(
                player.runState
            );


            return;
        }


        // =====================================
        // 第二次右键
        // =====================================
        //
        // 这里只认 pressed
        // 不认 held
        // =====================================

        // PlayerInput 和状态更新可能先后互换，同一次被拦截的按下不能重放。
        if (!player.inputData.momentumPressed)
            blockedPress = false;

        if (player.inputData.momentumPressed)
        {
            if (blockedPress)
                return;

            var prediction = player.GetComponent<PlayerMotor>().PredictBurstLanding();
            if (prediction.region == BurstLandingPrediction.Region.Buffer)
            {
                blockedPress = true;
                return;
            }

            if (prediction.region == BurstLandingPrediction.Region.Contact)
            {
                player.burstLandingMomentum.TryConfirmLanding();
                player.StateMachine.SwitchState(player.runState);
                return;
            }

           
            if (player.secondBurstOverlay == null)
            {
                Debug.LogError(
                    "[BURST WINDOW ERROR] " +
                    "secondBurstOverlay = NULL"
                );

                player.StateMachine.SwitchState(
                    player.runState
                );

                return;
            }


            // =================================
            // 第二次右键成功
            // → 进入幕布
            // =================================

            player.burstLandingMomentum.Release();
            player.secondBurstOverlay.Show();


            // =================================
            // 幕布已经进入之后
            // BurstWindowState 立即结束
            // =================================

            player.StateMachine.SwitchState(
                player.secondAimState
            );


            return;
        }
    }


    public void Exit()
    {
    }
}