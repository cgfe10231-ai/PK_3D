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
// 5. 在关闭幕布之前，把 A/B 交给
//    SecondAimCoordinateMapper
//
// 不负责：
// 1. 鼠标
// 2. StartPoint
// 3. EndPoint
// 4. 直线
// 5. 坐标转换数学
// 6. 贝塞尔曲线
// 7. 第二段移动
// =========================================

public class SecondBurstOverlay : MonoBehaviour
{
    [Header("真正的方形幕布")]
    public Image squareImage;

    [Header("玩家")]
    public PlayerController player;

    // =========================================
    // SquareImage RectTransform
    // =========================================

    public RectTransform SquareRect =>
        squareImage != null
            ? squareImage.rectTransform
            : null;

    // =========================================
    // SecondAimState 返回的最终结果
    //
    // 这里只保存 UI 层面的 A/B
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
        // -------------------------------------
        // 自动寻找 SquareImage
        // -------------------------------------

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

        // -------------------------------------
        // 检查
        // -------------------------------------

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
    // Show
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

        if (player == null)
        {
            Debug.LogError(
                "[SecondBurstOverlay] " +
                "player == NULL，无法传 OverlayReady"
            );

            return;
        }

        if (player.secondAimState == null)
        {
            Debug.LogError(
                "[SecondBurstOverlay] " +
                "player.secondAimState == NULL"
            );

            return;
        }

        player.secondAimState.SetOverlayReady(true);

        Debug.Log(
            "[SecondBurstOverlay] " +
            "已向 SecondAimState 传递 OverlayReady = true"
        );
    }

    // =========================================
    // ReceiveAimResult
    //
    // SecondAimState
    //      ↓
    // A / B / Direction
    //      ↓
    // ReceiveAimResult()
    //
    // 这里是关键边界：
    //
    // ① 先把 A/B 交给 CoordinateMapper
    // ② Mapper 完成坐标转换
    // ③ 转换成功
    // ④ Overlay 再关闭
    //
    // Overlay 关闭后，不再负责后续流程
    // =========================================

    public void ReceiveAimResult(
        Vector2 startPoint,
        Vector2 endPoint,
        Vector2 direction
    )
    {

        Debug.Log(
               "<color=#00FFFF>" +
               "[FLOW-02] Overlay → ReceiveAimResult()" +
               "</color>"
           );

        Debug.Log(
            $"[FLOW-02] Start={startPoint} | " +
            $"End={endPoint} | " +
            $"Direction={direction}"
        );



        // =====================================
        // 1. 保存原始幕布数据
        // =====================================

        ReceivedStartPoint =
            startPoint;

        ReceivedEndPoint =
            endPoint;

        ReceivedDirection =
            direction;

        HasAimResult =
            false;

        // Debug.Log(
        //     "<color=#00FFFF>" +
        //     "[SecondBurstOverlay] " +
        //     "收到 SecondAimState 最终结果" +
        //     "</color>"
        // );

        // Debug.Log(
        //     $"[SecondBurstOverlay] " +
        //     $"StartPoint = {ReceivedStartPoint}"
        // );

        // Debug.Log(
        //     $"[SecondBurstOverlay] " +
        //     $"EndPoint = {ReceivedEndPoint}"
        // );

        // Debug.Log(
        //     $"[SecondBurstOverlay] " +
        //     $"Direction = {ReceivedDirection}"
        // );

        // =====================================
        // 2. 检查 Player
        // =====================================

        if (player == null)
        {
            Debug.LogError(
                "[SecondBurstOverlay] " +
                "player == NULL，无法启动坐标转换"
            );

            return;
        }


        Debug.Log(
              "[FLOW-02] Player OK"
          );



        // =====================================
        // 3. 获取 CoordinateMapper
        // =====================================

        if (player.secondAimCoordinateMapper == null)
        {
            Debug.LogError(
                "[SecondBurstOverlay] " +
                "secondAimCoordinateMapper == NULL"
            );

            return;
        }

        Debug.Log(
               "<color=#00FFAA>" +
               "[FLOW-02] CoordinateMapper 引用 OK" +
               "</color>"
           );


        // =====================================
        // 4. 获取真正的 SquareRect
        //
        // 此时幕布还没有关闭
        // 所以这里读取最安全
        // =====================================

        RectTransform squareRect =
            SquareRect;

        if (squareRect == null)
        {
            Debug.LogError(
                "[SecondBurstOverlay] " +
                "SquareRect == NULL，无法进行坐标转换"
            );

            return;
        }


           Debug.Log(
            $"[FLOW-02] SquareRect size = " +
            $"{squareRect.rect.size}"
        );

        // =====================================
        // 5. 发指令给 CoordinateMapper
        //
        // 这里完成真正的：
        //
        // Curtain A/B
        //      ↓
        // World A/B
        // =====================================

        Debug.Log(
             $"[FLOW-02] SquareRect size = " +
             $"{squareRect.rect.size}"
         );


        bool conversionSuccess =
            player.secondAimCoordinateMapper.ReceiveAimResult(
                startPoint,
                endPoint,
                squareRect
            );


        Debug.Log(
$"<color=#FFFF00>" +
$"[FLOW-02] Mapper 返回 = {conversionSuccess}" +
$"</color>"
);


        if (!conversionSuccess)
        {
            Debug.LogError(
                "[SecondBurstOverlay] " +
                "CoordinateMapper 坐标转换失败，" +
                "本次不关闭幕布"
            );

            return;
        }

        // =====================================
        // 6. Mapper 已经完成坐标转换
        // =====================================

        HasAimResult = true;


        Debug.Log(
              "<color=#00FF88>" +
              "[FLOW-02] Mapper 转换成功" +
              "</color>"
          );

        
        Debug.Log(
            "<color=#FFFF00>" +
            "[FLOW-02] → Hide Overlay" +
            "</color>"
        );



        // =====================================
        // 7. Overlay 完成自己的工作
        //
        // 现在才关闭幕布
        // =====================================

        Hide();

            Debug.Log(
            "<color=#00FF88>" +
            "[FLOW-02] Overlay.Hide() 完成" +
            "</color>"
            );


    }

    // =========================================
    // Hide
    // =========================================

    public void Hide()
    {
        Debug.Log(
            "<color=#FFAA00>" +
            "[FLOW-02-HIDE] 开始关闭 SecondBurstOverlay" +
            "</color>"
        );

        if (player != null &&
            player.secondAimState != null)
        {
            Debug.Log(
                "[FLOW-02-HIDE] " +
                "SecondAimState.SetOverlayReady(false)"
            );

            player.secondAimState.SetOverlayReady(false);
        }

        Debug.Log(
            $"[FLOW-02-HIDE] " +
            $"关闭前 activeSelf = {gameObject.activeSelf}"
        );

        gameObject.SetActive(false);

        Debug.Log(
            $"<color=#00FF88>" +
            $"[FLOW-02-HIDE] 关闭后 activeSelf = {gameObject.activeSelf}" +
            $"</color>"
        );
    }
}