using System.Collections;
using UnityEngine;

public class MomentumBurstAutoTest : MonoBehaviour
{
    [Header("测试起点")]
    [SerializeField] private Transform startPoint;

    [Header("两次测试之间的等待")]
    [SerializeField] private float repeatDelay = 0.2f;

    [Header("自动循环")]
    [SerializeField] private bool loop = true;

    private PlayerController player;

    private void Start()
    {
        player = GetComponent<PlayerController>();

        StartCoroutine(AutoTestLoop());
    }

    private IEnumerator AutoTestLoop()
    {
        // 等 PlayerController.Start() 初始化完成
        yield return null;

        while (loop)
        {
            // =========================
            // 1. 回到指定测试起点
            // =========================

            ResetPlayer();

            yield return new WaitForSeconds(repeatDelay);


            // =========================
            // 2. 使用起点的朝向作为爆发方向
            // =========================

            Vector3 direction = startPoint.forward;


            // =========================
            // 3. 正常进入 MomentumBurstState
            // =========================

            player.SwitchToMomentumBurst(direction);


            // =========================
            // 4. 等 MomentumBurstState 自己结束
            //
            // ReflectBurst() 不会离开状态
            // 所以发生多少次折射都继续等
            // =========================

            while (player.GetCurrentState() == player.momentumBurstState)
            {
                yield return null;
            }


            // =========================
            // 5. State 结束
            // 下一轮重新开始
            // =========================
        }
    }

    private void ResetPlayer()
    {
        player.controller.enabled = false;

        transform.SetPositionAndRotation(
            startPoint.position,
            startPoint.rotation
        );

        player.controller.enabled = true;

        player.velocity = Vector3.zero;

        player.motionData.momentumVelocity =
            Vector3.zero;
    }
}