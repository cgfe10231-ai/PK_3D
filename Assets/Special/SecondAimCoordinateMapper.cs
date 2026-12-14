using UnityEngine;

// =========================================
// 第二段瞄准坐标转换器
//
// 职责：
// 1. 接收 SecondBurstOverlay 的 A / B
// 2. 将幕布坐标转换成游戏世界坐标
// 3. 保存转换后的 World A / World B
//
// 不负责：
// 1. 鼠标
// 2. Overlay
// 3. 贝塞尔曲线
// 4. 玩家移动
// 5. StateMachine
// =========================================

public class SecondAimCoordinateMapper : MonoBehaviour
{
    // =========================================
    // 世界距离参数
    // =========================================

    [Header("World Distance")]
    [Tooltip("幕布完整宽度 / 高度对应多少世界单位。")]
    [SerializeField]
    private float worldDistancePerFullSquare = 10f;

    [Tooltip("从 A 到 B 的总抬升量（Unity 世界单位），与水平距离无关。")]
    [SerializeField]
    private float totalHeightRise = 0.3f;


    // =========================================
    // 转换后的世界坐标
    // =========================================

    private Vector3 convertedStartWorld;
    private Vector3 convertedEndWorld;


    // =========================================
    // 是否已经拥有有效转换结果
    // =========================================

    private bool hasConvertedResult;


    // =========================================
    // 对外读取
    // =========================================

    public bool HasConvertedResult =>
        hasConvertedResult;


    public Vector3 ConvertedStartWorld =>
        convertedStartWorld;


    public Vector3 ConvertedEndWorld =>
        convertedEndWorld;


    public Vector3 ConvertedDirection
    {
        get
        {
            Vector3 direction =
                convertedEndWorld -
                convertedStartWorld;

            if (direction.sqrMagnitude <= 0.0001f)
            {
                return Vector3.zero;
            }

            return direction.normalized;
        }
    }


    // =========================================
    // Awake
    // =========================================

    private void Awake()
    {
        hasConvertedResult = false;

        Debug.Log(
            "<color=#AA66FF>" +
            "[MAPPER-00] SecondAimCoordinateMapper Awake" +
            "</color>"
        );

        Debug.Log(
            $"[MAPPER-00] attached object = {gameObject.name}"
        );

        Debug.Log(
            $"[MAPPER-00] worldDistancePerFullSquare = " +
            $"{worldDistancePerFullSquare}"
        );
    }


    // =========================================
    // 接收幕布结果
    //
    // SecondBurstOverlay
    //      ↓
    // ReceiveAimResult()
    //      ↓
    // CoordinateMapper
    // =========================================

    public bool ReceiveAimResult(
        Vector2 curtainA,
        Vector2 curtainB,
        RectTransform squareRect
    )
    {
        Debug.Log(
            "<color=#00FFFF>" +
            "========================================" +
            "</color>"
        );

        Debug.Log(
            "<color=#00FFFF>" +
            "[MAPPER-01] ReceiveAimResult() ENTER" +
            "</color>"
        );


        // =====================================
        // 1. 最先检查 squareRect
        //
        // ★ 注意：
        // 必须先检查 NULL
        // 再访问 squareRect.rect
        // =====================================

        if (squareRect == null)
        {
            Debug.LogError(
                "<color=#FF3333>" +
                "[MAPPER-01 ERROR] squareRect == NULL" +
                "</color>"
            );

            return false;
        }


        Debug.Log(
            "[MAPPER-01] squareRect = OK"
        );


        // =====================================
        // 2. 输出输入数据
        // =====================================

        Debug.Log(
            $"[MAPPER-01] Curtain A = {curtainA}"
        );

        Debug.Log(
            $"[MAPPER-01] Curtain B = {curtainB}"
        );

        Debug.Log(
            $"[MAPPER-01] Square Size = " +
            $"{squareRect.rect.size}"
        );

        Debug.Log(
            $"[MAPPER-01] Mapper Object = " +
            $"{gameObject.name}"
        );

        Debug.Log(
            $"[MAPPER-01] Mapper Position = " +
            $"{transform.position}"
        );

        Debug.Log(
            $"[MAPPER-01] Mapper Forward = " +
            $"{transform.forward}"
        );

        Debug.Log(
            $"[MAPPER-01] Mapper Right = " +
            $"{transform.right}"
        );


        // =====================================
        // 3. 清掉上一轮结果
        // =====================================

        hasConvertedResult = false;

        Debug.Log(
            "[MAPPER-02] Previous result cleared"
        );


        // =====================================
        // 4. 检查世界距离参数
        // =====================================

        if (worldDistancePerFullSquare <= 0f)
        {
            Debug.LogError(
                "<color=#FF3333>" +
                "[MAPPER-02 ERROR] " +
                "worldDistancePerFullSquare <= 0" +
                "</color>"
            );

            return false;
        }


        Debug.Log(
            $"[MAPPER-02] " +
            $"worldDistancePerFullSquare = " +
            $"{worldDistancePerFullSquare}"
        );


        // =====================================
        // 5. 读取幕布尺寸
        // =====================================

        Vector2 squareSize =
            squareRect.rect.size;

        Debug.Log(
            $"[MAPPER-03] SquareSize = {squareSize}"
        );


        if (squareSize.x <= 0.0001f ||
            squareSize.y <= 0.0001f)
        {
            Debug.LogError(
                "<color=#FF3333>" +
                "[MAPPER-03 ERROR] " +
                "SquareRect 尺寸无效" +
                "</color>"
            );

            return false;
        }


        Debug.Log(
            "<color=#00FF88>" +
            "[MAPPER-03] SquareRect 尺寸有效" +
            "</color>"
        );


        // =====================================
        // 6. A → B 的幕布位移
        // =====================================

        Vector2 curtainDelta =
            curtainB -
            curtainA;


        Debug.Log(
            $"[MAPPER-04] CurtainDelta = " +
            $"{curtainDelta}"
        );


        if (curtainDelta.sqrMagnitude <= 0.0001f)
        {
            Debug.LogError(
                "<color=#FF3333>" +
                "[MAPPER-04 ERROR] " +
                "Curtain A / B 几乎重合" +
                "</color>"
            );

            return false;
        }


        // =====================================
        // 7. 幕布坐标
        // ↓
        // 归一化坐标
        // =====================================

        float normalizedX =
            curtainDelta.x /
            squareSize.x;


        float normalizedY =
            curtainDelta.y /
            squareSize.y;

        float proximityX = 1f - Mathf.Clamp01(Mathf.Abs(normalizedX));
        float proximityY = 1f - Mathf.Clamp01(Mathf.Abs(normalizedY));
        float bendFactor = proximityX * proximityY;

        // 同号象限沿上轴叉乘水平弦的方向偏移，异号象限反向。
        float bendSide = Mathf.Sign(normalizedX) * Mathf.Sign(normalizedY);


        Debug.Log(
            $"[MAPPER-05] " +
            $"NormalizedX = {normalizedX:F4}"
        );

        Debug.Log(
            $"[MAPPER-05] " +
            $"NormalizedY = {normalizedY:F4}"
        );


        // =====================================
        // 8. Player Right
        // =====================================

        Vector3 right =
            transform.right;

        right.y = 0f;


        Debug.Log(
            $"[MAPPER-06] Raw Right = " +
            $"{transform.right}"
        );


        if (right.sqrMagnitude <= 0.0001f)
        {
            Debug.LogError(
                "<color=#FF3333>" +
                "[MAPPER-06 ERROR] " +
                "Player Right 无效" +
                "</color>"
            );

            return false;
        }


        right.Normalize();


        Debug.Log(
            $"[MAPPER-06] Flat Right = {right}"
        );


        // =====================================
        // 9. Player Forward
        // =====================================

        Vector3 forward =
            transform.forward;

        forward.y = 0f;


        Debug.Log(
            $"[MAPPER-07] Raw Forward = " +
            $"{transform.forward}"
        );


        if (forward.sqrMagnitude <= 0.0001f)
        {
            Debug.LogError(
                "<color=#FF3333>" +
                "[MAPPER-07 ERROR] " +
                "Player Forward 无效" +
                "</color>"
            );

            return false;
        }


        forward.Normalize();


        Debug.Log(
            $"[MAPPER-07] Flat Forward = " +
            $"{forward}"
        );


        // =====================================
        // 10. 玩家脚下
        // =====================================

        Vector3 startWorld =
            GetCharacterFootPosition();


        Debug.Log(
            $"[MAPPER-08] " +
            $"Character Foot = {startWorld}"
        );


        // =====================================
        // 11. 幕布 X
        // →
        // Player Right
        //
        // 幕布 Y
        // →
        // Player Forward
        // =====================================

        Vector3 worldOffset =
            right *
            (
                normalizedX *
                worldDistancePerFullSquare
            )

            +

            forward *
            (
                normalizedY *
                worldDistancePerFullSquare
            );


        Debug.Log(
            $"[MAPPER-09] WorldOffset = " +
            $"{worldOffset}"
        );


        // =====================================
        // 12. 得到世界 B
        // =====================================

        Vector3 endWorld =
            startWorld +
            worldOffset;

        endWorld.y = startWorld.y + totalHeightRise;


        Debug.Log(
            $"[MAPPER-10] World A = " +
            $"{startWorld}"
        );

        Debug.Log(
            $"[MAPPER-10] World B = " +
            $"{endWorld}"
        );


        // =====================================
        // 13. 保存结果
        // =====================================

        convertedStartWorld =
            startWorld;

        convertedEndWorld =
            endWorld;

        hasConvertedResult =
            true;


        // =====================================
        // World A / World B
        // ↓
        // SecondBezierAim
        // =====================================

        SecondBezierAim bezierAim =
            GetComponent<SecondBezierAim>();

        if (bezierAim == null)
        {
            Debug.LogError(
                "[MAPPER-11 ERROR] " +
                "Player 上找不到 SecondBezierAim"
            );

           

            return false;
        }

        Debug.Log(
            "<color=#00FFFF>" +
            "[MAPPER-11] → SecondBezierAim.BeginCurve()" +
            "</color>"
        );

        bezierAim.BeginCurve(
            convertedStartWorld,
            convertedEndWorld,
            bendFactor * bendSide
        );

        Debug.Log(
            $"[MAPPER-11] " +
            $"Bezier.IsComplete = {bezierAim.IsComplete}"
        );

        hasConvertedResult = false;

        // =====================================
        // 14. Scene 里画一条线
        //
        // 用于确认：
        // 世界 A → 世界 B
        // 是否真的算出来
        // =====================================

        Debug.DrawLine(
            convertedStartWorld,
            convertedEndWorld,
            Color.cyan,
            5f
        );


        Debug.Log(
            "<color=#00FF88>" +
            "[MAPPER-12] Debug.DrawLine created" +
            "</color>"
        );


        Debug.Log(
            "<color=#00FF88>" +
            "========================================" +
            "</color>"
        );


        return true;
    }


    // =========================================
    // 获取玩家脚下世界位置
    // =========================================

    private Vector3 GetCharacterFootPosition()
    {
        Debug.Log(
            "[MAPPER-FOOT] GetCharacterFootPosition()"
        );


        CharacterController controller =
            GetComponent<CharacterController>();


        // =====================================
        // CharacterController 存在
        // =====================================

        if (controller != null)
        {
            Debug.Log(
                "[MAPPER-FOOT] CharacterController = OK"
            );

            Vector3 centerWorld =
                transform.TransformPoint(
                    controller.center
                );


            Vector3 footWorld =
                centerWorld -
                transform.up *
                (controller.height * 0.5f);


            Debug.Log(
                $"[MAPPER-FOOT] " +
                $"Controller Center World = " +
                $"{centerWorld}"
            );

            Debug.Log(
                $"[MAPPER-FOOT] " +
                $"Controller Height = " +
                $"{controller.height}"
            );

            Debug.Log(
                $"[MAPPER-FOOT] " +
                $"Foot World = " +
                $"{footWorld}"
            );


            return footWorld;
        }


        // =====================================
        // 没有 CharacterController
        // =====================================

        Debug.LogWarning(
            "<color=#FFAA00>" +
            "[MAPPER-FOOT] " +
            "CharacterController = NULL，" +
            "直接使用 transform.position" +
            "</color>"
        );


        return transform.position;
    }
}