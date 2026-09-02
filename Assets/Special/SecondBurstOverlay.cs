using UnityEngine;
using UnityEngine.UI;

// =========================================
// 第二段全屏幕布
//
// 职责：
// 1. 打开全屏幕布
// 2. 关闭全屏幕布
// 3. 通知 SecondAimState：幕布已打开
// 4. 接收 SecondAimState 的最终瞄准结果
//
// 不负责：
// 1. 鼠标
// 2. StartPoint
// 3. EndPoint
// 4. 直线
// 5. 方向计算
// =========================================

public class SecondBurstOverlay : MonoBehaviour
{
    [Header("真正的方形幕布")]
    public Image squareImage;


    [Header("玩家")]
    public PlayerController player;


    // =========================================
    // SquareImage 的 RectTransform
    //
    // SecondAimState 用它判断：
    // 鼠标是否点在真正的方形幕布内部
    // =========================================

    public RectTransform SquareRect =>
        squareImage != null
            ? squareImage.rectTransform
            : null;


    // =========================================
    // SecondAimState 返回的最终结果
    // =========================================

    public Vector2 ReceivedStartPoint
    {
        get;
        private set;
    }


    public Vector2 ReceivedEndPoint
    {
        get;
        private set;
    }


    public Vector2 ReceivedDirection
    {
        get;
        private set;
    }


    public bool HasAimResult
    {
        get;
        private set;
    }


    // =========================================
    // Awake
    // =========================================

    private void Awake()
    {
        // -------------------------------
        // 自动寻找 SquareImage
        // -------------------------------

        if (squareImage == null)
        {
            Transform child =
                transform.Find("SquareImage");

            if (child != null)
            {
                squareImage =
                    child.GetComponent<Image>();
            }
        }


        // -------------------------------
        // 检查引用
        // -------------------------------

        if (squareImage == null)
        {
            Debug.LogError(
                "[SecondBurstOverlay] " +
                "SquareImage = NULL"
            );
        }


        if (player == null)
        {
            Debug.LogError(
                "[SecondBurstOverlay] " +
                "PlayerController = NULL，" +
                "请在 Inspector 中把 Player 拖进 player"
            );
        }
    }


    // =========================================
    // 开幕布
    //
    // BurstWindowState → Show()
    // =========================================

    public void Show()
    {
        HasAimResult = false;


        gameObject.SetActive(true);


        Debug.Log(
            "[SecondBurstOverlay] 幕布已打开"
        );


        // =====================================
        // PlayerController
        // =====================================

        if (player == null)
        {
            Debug.LogError(
                "[SecondBurstOverlay] " +
                "player == NULL，无法传 OverlayReady"
            );

            return;
        }


        // =====================================
        // SecondAimState
        // =====================================

        if (player.secondAimState == null)
        {
            Debug.LogError(
                "[SecondBurstOverlay] " +
                "player.secondAimState == NULL，" +
                "无法传 OverlayReady"
            );

            return;
        }


        // =====================================
        // 真正传参
        // =====================================

        player.secondAimState.SetOverlayReady(true);


        Debug.Log(
            "[SecondBurstOverlay] " +
            "已向 SecondAimState 传递 " +
            "OverlayReady = true"
        );
    }


    // =========================================
    // 接收 SecondAimState 最终结果
    //
    // SecondAimState
    //      ↓
    // StartPoint
    // EndPoint
    // Direction
    //      ↓
    // ReceiveAimResult()
    //      ↓
    // Hide()
    // =========================================

    public void ReceiveAimResult(
        Vector2 startPoint,
        Vector2 endPoint,
        Vector2 direction
    )
    {
        ReceivedStartPoint =
            startPoint;

        ReceivedEndPoint =
            endPoint;

        ReceivedDirection =
            direction;

        HasAimResult =
            true;


        Debug.Log(
            "<color=#00FFFF>" +
            "[SecondBurstOverlay] " +
            "收到 SecondAimState 最终结果" +
            "</color>"
        );


        Debug.Log(
            $"[SecondBurstOverlay] " +
            $"StartPoint = {ReceivedStartPoint}"
        );


        Debug.Log(
            $"[SecondBurstOverlay] " +
            $"EndPoint = {ReceivedEndPoint}"
        );


        Debug.Log(
            $"[SecondBurstOverlay] " +
            $"Direction = {ReceivedDirection}"
        );


        // =====================================
        // 收到结果
        // → 关闭幕布
        // =====================================

        Hide();
    }


    // =========================================
    // 关幕布
    // =========================================

    public void Hide()
    {
        // -------------------------------------
        // 通知 SecondAimState：
        // 这一轮结束
        // -------------------------------------

        if (player != null &&
            player.secondAimState != null)
        {
            player.secondAimState.SetOverlayReady(false);
        }


        gameObject.SetActive(false);


        Debug.Log(
            "[SecondBurstOverlay] 幕布已关闭"
        );
    }
}