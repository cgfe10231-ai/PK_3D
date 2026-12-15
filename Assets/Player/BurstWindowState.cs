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

    public float windowTime = 0.5f;


    public BurstWindowState(PlayerController player)
    {
        this.player = player;
    }


    public void Enter()
    {
        timer = 0f;
    }


    public void Update()
    {

        if (player == null)
            return;

        if (player.burstLandingMomentum.TryLand())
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

        if (player.inputData.momentumPressed)
        {
           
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


            if (player.sensor.TryGetBurstGroundDistance(out float distance) &&
                BurstLandingPrediction.EntersBuffer(distance, player.motionData,
                    player.moveConfig, Time.deltaTime))
                return;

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