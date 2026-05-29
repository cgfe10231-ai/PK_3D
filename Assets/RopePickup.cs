using UnityEngine;

public class RopePickup : MonoBehaviour
{
    public GameObject pickupUI;

    private bool playerInRange = false;
    

    void Start()
    {
        if (pickupUI != null)
        {
            pickupUI.SetActive(false);
        }
    }

    void Update()
    {
        // 🔴【最外层无条件按键 Debug】
        // 只要你在游戏里按了 F，无论身在何处，都会雷打不动地打印这一行。
        // 用它来测试：你的键盘按键有没有被 Unity 成功接收？游戏视窗有没有聚焦？
        if (Input.GetKeyDown(KeyCode.F))
        {
            Debug.Log($"<color=orange>[底圈检测] 捕获到键盘按下 F 键！此时脚本内的 playerInRange = {playerInRange}</color>");
        }

        // 🔴 你原本的条件判断，哪怕一个字母我都没有动
        if (playerInRange && Input.GetKeyDown(KeyCode.F))
        {
            Pickup();
        }
    }

    void Pickup()
    {
        Debug.Log("<color=red>【核心触发成功】已经成功进入了 Pickup() 方法！绳子即将销毁！</color>");

        // 以后这里可以：
        // PlayerInventory.hasRope = true;

        Destroy(gameObject);
    }

    private void OnTriggerEnter(Collider other)
    {
        // 🔴【Trigger 进入裸奔 Debug】
        // 只要有任何碰撞体（无论是桌子、玩家、还是脚底探测器）掠过这个物体的 Trigger 边界，立刻打印
        Debug.Log($"<color=cyan>[物理事件] OnTriggerEnter 被触发！撞击者名称 = {other.name}, 标签 Tag = {other.tag}</color>");

        if (other.CompareTag("Player"))
        {
            playerInRange = true;
            
            // 🔴【条件通过 Debug】
            Debug.Log("<color=yellow>[状态变更] 撞击者 Tag 匹配 'Player' 成功！playerInRange 已变为 true！</color>");

            if (pickupUI != null)
            {
                pickupUI.SetActive(true);
            }
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            playerInRange = false;
            
            // 🔴【离开事件 Debug】
            Debug.Log("<color=white>[状态变更] Player 离开了范围，playerInRange 已恢复为 false</color>");

            if (pickupUI != null)
            {
                pickupUI.SetActive(false);
            }
        }
    }
}