using UnityEngine;
using UnityEngine.UI;

// =========================================
// 第二段瞄准
//
// Hierarchy:
//
// Canvas
// └── SecondBurstOverlay
//     ├── SquareImage
//     │   └── SecondBurstSquare.cs
//     │
//     ├── StartPoint
//     │
//     └── EndPoint
//
// -----------------------------------------
// 职责
//
// SecondBurstOverlay：
//     开 / 关全屏幕布
//     与本状态通信
//
// SecondBurstSquare：
//     控制 SquareImage 的尺寸
//
// SecondAimState：
//     鼠标
//     点击判定
//     StartPoint
//     EndPoint
//     直线
//     方向
//     最终确认
//
// -----------------------------------------
// 流程
//
// Overlay.Show()
//      ↓
// OverlayReady = true
//      ↓
// SecondAimState.Enter()
//      ↓
// 鼠标出现
//      ↓
// 第一次点击幕布
//      ↓
// StartPoint 出现
//      ↓
// 第二次点击幕布
//      ↓
// EndPoint 出现
//      ↓
// 两个点都出现
//      ↓
// 生成直线
//      ↓
// 等待 ConfirmAim()
//
// 注意：
// 第二次点击不会自动关闭幕布。
// =========================================

public class SecondAimState : IPlayerState
{
    // =========================================
    // 玩家
    // =========================================

    private readonly PlayerController player;

    // =========================================
    // 全屏幕布
    // =========================================

    private SecondBurstOverlay overlay;

    // =========================================
    // 两个点
    //
    // 它们属于 SecondBurstOverlay
    // =========================================

    private RectTransform startPointObject;
    private RectTransform endPointObject;

    // =========================================
    // 两个点的 Overlay Local 坐标
    //
    // 用于数学计算
    // =========================================

    private Vector2 startPoint;
    private Vector2 endPoint;

    // =========================================
    // 两个点是否已经确定
    // =========================================

    private bool hasStartPoint;
    private bool hasEndPoint;

    // =========================================
    // Overlay → SecondAimState
    // =========================================

    private bool overlayReady;

    // =========================================
    // 初始化是否成功
    // =========================================

    private bool initialized;

    // =========================================
    // 直线
    // =========================================

    private Image straightLine;

    // =========================================
    // Point Sprite
    // =========================================

    private Sprite pointSprite;

    // =========================================
    // Line Sprite
    // =========================================

    private Sprite lineSprite;

    // =========================================
    // 视觉参数
    // =========================================

    private const float PointSize = 30f;
    private const float LineWidth = 4f;

    // =========================================
    // 构造
    // =========================================

    private bool waitingForVisualConfirm;
    private float visualConfirmTimer;

    private const float VisualConfirmDelay = 0.3f;

    // ========================================

    public SecondAimState(PlayerController player)
    {
        this.player = player;
    }

    // =========================================
    // Overlay → SecondAimState
    // =========================================

    public void SetOverlayReady(bool value)
    {
        overlayReady = value;

        Debug.Log(
            $"<color=#FFD700>" +
            $"[SecondAim] OverlayReady = {overlayReady}" +
            $"</color>"
        );
    }

    // =========================================
    // Enter
    // =========================================

    public void Enter()
    {
        initialized = false;

        // =====================================
        // 必须先收到 OverlayReady
        // =====================================

        if (!overlayReady)
        {
            Debug.LogError(
                "[SecondAim] " +
                "没有收到 SecondBurstOverlay 的 bool=true，" +
                "禁止开始第二段瞄准！"
            );
            return;
        }

        // =====================================
        // Player
        // =====================================

        if (player == null)
        {
            Debug.LogError("[SecondAim] PlayerController = NULL");
            return;
        }

        // =====================================
        // Overlay
        // =====================================

        overlay = player.secondBurstOverlay;

        if (overlay == null)
        {
            Debug.LogError(
                "[SecondAim] " +
                "player.secondBurstOverlay = NULL"
            );
            return;
        }

        // =====================================
        // SquareImage
        //
        // 只用它作为“允许点击区域”
        // =====================================

        if (overlay.SquareRect == null)
        {
            Debug.LogError(
                "[SecondAim] " +
                "SecondBurstOverlay/SquareImage RectTransform = NULL"
            );
            return;
        }

        // =====================================
        // StartPoint
        // EndPoint
        //
        // 都是 Overlay 的直接子物体
        // =====================================

        Transform startTransform = overlay.transform.Find("StartPoint");
        Transform endTransform = overlay.transform.Find("EndPoint");

        if (startTransform == null)
        {
            Debug.LogError(
                "[SecondAim] " +
                "SecondBurstOverlay/StartPoint = NULL"
            );
            return;
        }

        if (endTransform == null)
        {
            Debug.LogError(
                "[SecondAim] " +
                "SecondBurstOverlay/EndPoint = NULL"
            );
            return;
        }

        // =====================================
        // RectTransform
        // =====================================

        startPointObject = startTransform.GetComponent<RectTransform>();
        endPointObject = endTransform.GetComponent<RectTransform>();

        if (startPointObject == null)
        {
            Debug.LogError(
                "[SecondAim] " +
                "StartPoint RectTransform = NULL"
            );
            return;
        }

        if (endPointObject == null)
        {
            Debug.LogError(
                "[SecondAim] " +
                "EndPoint RectTransform = NULL"
            );
            return;
        }

        // =====================================
        // 准备两个点
        // =====================================

        PreparePointVisual(startPointObject);
        PreparePointVisual(endPointObject);

        // =====================================
        // 清空本轮数据
        // =====================================

        hasStartPoint = false;
        hasEndPoint = false;
        startPoint = Vector2.zero;
        endPoint = Vector2.zero;

        waitingForVisualConfirm = false;
        visualConfirmTimer = 0f;

        // =====================================
        // 点默认隐藏
        // =====================================

        startPointObject.gameObject.SetActive(false);
        endPointObject.gameObject.SetActive(false);

        // =====================================
        // 创建直线
        //
        // 这里只创建
        // 不显示
        // =====================================

        CreateStraightLine();

        // =====================================
        // 鼠标出现
        // =====================================

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        // =====================================
        // 初始化完成
        // =====================================

        initialized = true;
        if (player.secondBurstCamera)
            player.secondBurstCamera.BeginSecondAim();

        Debug.Log(
            "<color=#00FFFF>" +
            "[SecondAim] READY → CLICK A" +
            "</color>"
        );
    }

    // =========================================
    // Update
    // =========================================

    public void Update()
    {
        if (!initialized)
            return;

        if (!overlayReady)
            return;

        if (overlay == null)
            return;


        // =====================================
        // 视觉确认等待
        //
        // A/B 和直线已经显示出来
        // 这里故意不立刻关闭幕布
        // =====================================

        if (waitingForVisualConfirm)
        {
            visualConfirmTimer += Time.unscaledDeltaTime;

            if (visualConfirmTimer >= VisualConfirmDelay)
            {
                waitingForVisualConfirm = false;
                visualConfirmTimer = 0f;

                ConfirmAim();
            }

            return;
        }



        // =====================================
        // 第一次点击
        // =====================================

        if (!hasStartPoint)
        {
            if (Input.GetMouseButtonDown(0) &&
                TryGetPointOnSquare(
                    out Vector3 startWorldPosition,
                    out Vector2 startOverlayPosition
                ))
            {
                // -----------------------------
                // 保存逻辑坐标
                // -----------------------------

                startPoint = startOverlayPosition;
                hasStartPoint = true;

                // -----------------------------
                // 设置实际 UI 世界位置
                //
                // 不使用 anchoredPosition
                // -----------------------------

                startPointObject.position = startWorldPosition;

                // -----------------------------
                // 显示
                // -----------------------------

                startPointObject.gameObject.SetActive(true);
                startPointObject.SetAsLastSibling();

                Debug.Log(
                    "<color=#00FF88>" +
                    "[SecondAim] START POINT = " +
                    $"Local={startPoint} | " +
                    $"World={startWorldPosition}" +
                    "</color>"
                );

                return;
            }
        }

        // =====================================
        // 第二次点击
        // =====================================

        if (hasStartPoint && !hasEndPoint)
        {
            if (Input.GetMouseButtonDown(0) &&
                TryGetPointOnSquare(
                    out Vector3 endWorldPosition,
                    out Vector2 endOverlayPosition
                ))
            {
                // -----------------------------
                // 保存逻辑坐标
                // -----------------------------

                endPoint = endOverlayPosition;
                hasEndPoint = true;

                // -----------------------------
                // 设置实际 UI 世界位置
                // -----------------------------

                endPointObject.position = endWorldPosition;

                // -----------------------------
                // 显示
                // -----------------------------

                endPointObject.gameObject.SetActive(true);

                // =================================
                // 两个点现在都存在
                // 才开始画线
                // =================================

                // if (startPointObject.gameObject.activeInHierarchy &&
                //     endPointObject.gameObject.activeInHierarchy)
                // {
                //     UpdateStraightLine();


                // }

                // endPointObject.SetAsLastSibling();

                // Debug.Log(
                //     "<color=#00FF88>" +
                //     "[SecondAim] END POINT = " +
                //     $"Local={endPoint} | " +
                //     $"World={endWorldPosition}" +
                //     "</color>"
                // );

                // Debug.Log(
                //     "<color=#FFD700>" +
                //     "[SecondAim] START ━━━━━━━━━ END" +
                //     "</color>"
                // );

                // // =================================
                // // 注意：
                // //
                // // 不调用 ConfirmAim()
                // // 不关闭 Overlay
                // // 不删除 Line
                // // =================================

                // return;

                if (startPointObject.gameObject.activeInHierarchy &&
                     endPointObject.gameObject.activeInHierarchy)
                {
                    UpdateStraightLine();

                    Debug.Log(
                        "<color=#00FFFF>" +
                        "[SecondAim] TWO POINTS CONNECTED → CONFIRM AIM" +
                        "</color>"
                    );

                    // ConfirmAim();
#if UNITY_EDITOR // TASK08
        Task08Trace.Log(player, "SecondAimState.BSelected");
#endif // TASK08
                    waitingForVisualConfirm = true;
                    visualConfirmTimer = 0f;
                }

                endPointObject.SetAsLastSibling();
                return;
            }
        }

        // =====================================
        // 两个点已经存在
        //
        // 每帧同步直线
        //
        // 这样线永远跟着两个点
        // =====================================

        if (hasStartPoint && hasEndPoint)
        {
            UpdateStraightLine();
        }
    }

    // =========================================
    // 判断鼠标是否在真正的方形幕布内
    //
    // 返回：
    //
    // worldPosition
    //     鼠标对应的 Overlay World Position
    //
    // overlayLocalPosition
    //     同一个位置对应的 Overlay Local Position
    // =========================================

    private bool TryGetPointOnSquare(
        out Vector3 worldPosition,
        out Vector2 overlayLocalPosition
    )
    {
        worldPosition = Vector3.zero;
        overlayLocalPosition = Vector2.zero;

        if (overlay == null)
            return false;

        // =====================================
        // SquareImage
        // =====================================

        RectTransform squareRect = overlay.SquareRect;

        if (squareRect == null)
            return false;

        // =====================================
        // Overlay
        // =====================================

        RectTransform overlayRect = overlay.GetComponent<RectTransform>();

        if (overlayRect == null)
            return false;

        // =====================================
        // Canvas
        // =====================================

        Canvas canvas = squareRect.GetComponentInParent<Canvas>();

        if (canvas == null)
        {
            Debug.LogError(
                "[SecondAim] " +
                "SquareImage 找不到 Canvas"
            );
            return false;
        }

        // =====================================
        // Camera
        // =====================================

        Camera cam = null;

        if (canvas.renderMode != RenderMode.ScreenSpaceOverlay)
        {
            cam = canvas.worldCamera;
        }

        // =====================================
        // 第一层：
        //
        // Screen
        // →
        // SquareImage
        //
        // 只负责判断是不是幕布内部
        // =====================================

        bool insideSquare = RectTransformUtility.RectangleContainsScreenPoint(
            squareRect,
            Input.mousePosition,
            cam
        );

        if (!insideSquare)
        {
            return false;
        }

        // =====================================
        // 第二层：
        //
        // Screen
        // →
        // Overlay World
        // =====================================

        if (!RectTransformUtility.ScreenPointToWorldPointInRectangle(
                overlayRect,
                Input.mousePosition,
                cam,
                out worldPosition
            ))
        {
            return false;
        }

        // =====================================
        // 第三层：
        //
        // World
        // →
        // Overlay Local
        // =====================================

        Vector3 localPosition = overlayRect.InverseTransformPoint(worldPosition);

        overlayLocalPosition = new Vector2(
            localPosition.x,
            localPosition.y
        );

        // Debug.Log(
        //     $"<color=#00FFAA>" +
        //     $"[SecondAim] CLICK VALID | " +
        //     $"Screen={Input.mousePosition} | " +
        //     $"World={worldPosition} | " +
        //     $"OverlayLocal={overlayLocalPosition}" +
        //     $"</color>"
        // );

        return true;
    }

    // =========================================
    // 配置 Point
    //
    // StartPoint / EndPoint
    // 本来是空物体。
    //
    // 这里给它们增加真正的 UI Graphic。
    // =========================================

    private void PreparePointVisual(RectTransform point)
    {
        if (point == null)
            return;

        // =====================================
        // Pivot
        //
        // position 指向点中心
        // =====================================

        point.pivot = new Vector2(0.5f, 0.5f);
        point.localScale = Vector3.one;
        point.localRotation = Quaternion.identity;
        point.sizeDelta = new Vector2(PointSize, PointSize);

        // =====================================
        // Image
        // =====================================

        Image image = point.GetComponent<Image>();

        if (image == null)
        {
            image = point.gameObject.AddComponent<Image>();
        }

        image.sprite = GetPointSprite();
        image.color = Color.black;
        image.enabled = true;
        image.raycastTarget = false;
        image.maskable = false;
        image.material = null;

        // =====================================
        // CanvasRenderer
        // =====================================

        CanvasRenderer renderer = point.GetComponent<CanvasRenderer>();

        if (renderer != null)
        {
            renderer.cull = false;
        }

        // =====================================
        // CanvasGroup
        // =====================================

        CanvasGroup group = point.GetComponent<CanvasGroup>();

        if (group != null)
        {
            group.alpha = 1f;
        }
    }

    // =========================================
    // 获取黑色圆点 Sprite
    // =========================================

    private Sprite GetPointSprite()
    {
        if (pointSprite != null)
            return pointSprite;

        const int textureSize = 32;

        Texture2D texture = new Texture2D(
            textureSize,
            textureSize,
            TextureFormat.RGBA32,
            false
        );

        Vector2 center = new Vector2(textureSize * 0.5f, textureSize * 0.5f);
        float radius = textureSize * 0.45f;

        for (int y = 0; y < textureSize; y++)
        {
            for (int x = 0; x < textureSize; x++)
            {
                float distance = Vector2.Distance(
                    new Vector2(x + 0.5f, y + 0.5f),
                    center
                );

                texture.SetPixel(
                    x,
                    y,
                    distance <= radius ? Color.white : Color.clear
                );
            }
        }

        texture.Apply();

        pointSprite = Sprite.Create(
            texture,
            new Rect(0f, 0f, textureSize, textureSize),
            new Vector2(0.5f, 0.5f),
            100f
        );

        pointSprite.name = "SecondAimPointSprite";

        return pointSprite;
    }

    // =========================================
    // 创建直线
    // =========================================

    private void CreateStraightLine()
    {
        // =====================================
        // 删除上一条
        // =====================================

        if (straightLine != null)
        {
            Object.Destroy(straightLine.gameObject);
            straightLine = null;
        }

        // =====================================
        // 创建 UI GameObject
        // =====================================

        GameObject lineObject = new GameObject(
            "SecondAimStraightLine",
            typeof(RectTransform),
            typeof(Image)
        );

        // =====================================
        // 直线属于 Overlay
        // =====================================

        lineObject.transform.SetParent(overlay.transform, false);
        lineObject.transform.localScale = Vector3.one;

        // =====================================
        // Image
        // =====================================

        straightLine = lineObject.GetComponent<Image>();
        straightLine.sprite = GetLineSprite();
        straightLine.type = Image.Type.Simple;
        straightLine.color = Color.black;
        straightLine.enabled = false;
        straightLine.raycastTarget = false;
        straightLine.maskable = false;
        straightLine.material = null;

        // =====================================
        // RectTransform
        // =====================================

        RectTransform lineRect = straightLine.rectTransform;

        lineRect.anchorMin = new Vector2(0.5f, 0.5f);
        lineRect.anchorMax = new Vector2(0.5f, 0.5f);
        lineRect.pivot = new Vector2(0.5f, 0.5f);
        lineRect.localPosition = Vector3.zero;
        lineRect.localRotation = Quaternion.identity;
        lineRect.localScale = Vector3.one;
        lineRect.sizeDelta = new Vector2(0f, LineWidth);

        // =====================================
        // ★ 线放在 SquareImage 上面
        // ★ 又放在两个点下面
        // =====================================

        if (startPointObject != null)
        {
            lineObject.transform.SetSiblingIndex(
                startPointObject.GetSiblingIndex()
            );
        }
        else
        {
            lineObject.transform.SetAsLastSibling();
        }
    }

    // =========================================
    // 获取直线 Sprite
    // =========================================

    private Sprite GetLineSprite()
    {
        if (lineSprite != null)
            return lineSprite;

        Texture2D texture = new Texture2D(
            1,
            1,
            TextureFormat.RGBA32,
            false
        );

        texture.SetPixel(0, 0, Color.white);
        texture.Apply();

        lineSprite = Sprite.Create(
            texture,
            new Rect(0f, 0f, 1f, 1f),
            new Vector2(0.5f, 0.5f),
            1f
        );

        lineSprite.name = "SecondAimLineSprite";

        return lineSprite;
    }

    // =========================================
    // 根据两个真实显示点画线
    // =========================================

    private void UpdateStraightLine()
    {
        if (straightLine == null)
            return;

        if (overlay == null)
            return;

        if (startPointObject == null)
            return;

        if (endPointObject == null)
            return;

        // =====================================
        // 两个点都必须已经显示
        // =====================================

        if (!startPointObject.gameObject.activeInHierarchy ||
            !endPointObject.gameObject.activeInHierarchy)
        {
            straightLine.enabled = false;
            return;
        }

        // =====================================
        // Overlay
        // =====================================

        RectTransform overlayRect = overlay.GetComponent<RectTransform>();

        if (overlayRect == null)
        {
            straightLine.enabled = false;
            return;
        }

        // =====================================
        // ★ 直接读取两个点真实 World Position
        // =====================================

        Vector3 startWorld = startPointObject.position;
        Vector3 endWorld = endPointObject.position;

        // =====================================
        // World
        // →
        // Overlay Local
        // =====================================

        Vector3 startLocal3 = overlayRect.InverseTransformPoint(startWorld);
        Vector3 endLocal3 = overlayRect.InverseTransformPoint(endWorld);

        Vector2 startLocal = new Vector2(startLocal3.x, startLocal3.y);
        Vector2 endLocal = new Vector2(endLocal3.x, endLocal3.y);

        // =====================================
        // 两点差
        // =====================================

        Vector2 direction = endLocal - startLocal;
        float length = direction.magnitude;

        if (length <= 0.001f)
        {
            straightLine.enabled = false;
            return;
        }

        // =====================================
        // 中点
        // =====================================

        Vector2 midpoint = (startLocal + endLocal) * 0.5f;

        // =====================================
        // 角度
        // =====================================

        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;

        // =====================================
        // 设置线
        // =====================================

        RectTransform lineRect = straightLine.rectTransform;

        lineRect.localPosition = new Vector3(midpoint.x, midpoint.y, 0f);
        lineRect.localRotation = Quaternion.Euler(0f, 0f, angle);
        lineRect.localScale = Vector3.one;
        lineRect.sizeDelta = new Vector2(length, LineWidth);

        straightLine.enabled = true;
    }

    // =========================================
    // 最终确认
    //
    // 第二次点击不会自动调用
    // =========================================

    public void ConfirmAim()
    {
        // =====================================
        // 1. 当前状态必须真的处于瞄准中
        // =====================================

#if UNITY_EDITOR // TASK08
        Task08Trace.Log(player, "SecondAimState.ConfirmAim");
#endif // TASK08
        if (!initialized)
        {
            Debug.LogWarning(
                "[SecondAim] " +
                "当前没有处于可确认状态"
            );
            return;
        }

        // =====================================
        // 2. 必须有 StartPoint
        // =====================================

        if (!hasStartPoint)
        {
            Debug.LogWarning(
                "[SecondAim] " +
                "还没有 StartPoint"
            );
            return;
        }

        // =====================================
        // 3. 必须有 EndPoint
        // =====================================

        if (!hasEndPoint)
        {
            Debug.LogWarning(
                "[SecondAim] " +
                "还没有 EndPoint"
            );
            return;
        }

        // =====================================
        // 4. 两个点必须真的显示出来
        // =====================================

        if (!startPointObject.gameObject.activeInHierarchy ||
            !endPointObject.gameObject.activeInHierarchy)
        {
            Debug.LogWarning(
                "[SecondAim] " +
                "两个点没有全部显示"
            );
            return;
        }

        // =====================================
        // 5. 计算 A → B 的幕布方向
        // =====================================

        Vector2 direction = endPoint - startPoint;

        if (direction.sqrMagnitude <= 0.0001f)
        {
            Debug.LogWarning(
                "[SecondAim] " +
                "两个点重合，无法确定方向"
            );
            return;
        }

        direction.Normalize();

        Debug.Log(
            "<color=#00FFFF>" +
            "[SecondAim] FINAL AIM CONFIRMED | " +
            $"Start={startPoint} | " +
            $"End={endPoint} | " +
            $"Direction={direction}" +
            "</color>"
        );

        // =====================================
        // 6. 把最终结果回传给幕布
        //
        // ReceiveAimResult()
        //      ↓
        // Hide()
        //      ↓
        // 幕布关闭
        // =====================================

        if (overlay == null)
        {
            Debug.LogError(
                "[SecondAim] " +
                "overlay == NULL，无法回传最终结果"
            );
            return;
        }


        // 测试性debug
        Debug.Log(
            "<color=#00FFFF>" +
            "[FLOW-01] SecondAimState → ConfirmAim()" +
            "</color>"
        );

        Debug.Log(
            $"[FLOW-01] A={startPoint} | B={endPoint} | Direction={direction}"
        );


#if UNITY_EDITOR // TASK08
        Task08Trace.Log(player, "SecondAimState.BeforeOverlay");
#endif // TASK08
        overlay.ReceiveAimResult(
            startPoint,
            endPoint,
            direction
        );
#if UNITY_EDITOR // TASK08
        Task08Trace.Log(player, "SecondAimState.AfterOverlay");
#endif // TASK08



        // 测试性debug
        Debug.Log(
           "<color=#00FFFF>" +
           "[FLOW-03] SecondAimOverlay.ReceiveAimResult() 已返回" +
           "</color>"
        );

        Debug.Log(
            "<color=#FFFF00>" +
            "[FLOW-04] 准备 SwitchState → SecondBurstState" +
            "</color>"
        );

        // =====================================
        // 7. 幕布已经关闭
        //
        // 现在才正式切换 State
        // =====================================

        player.StateMachine.SwitchState(
            player.secondBurstState
        );


        // 测试性debug
        Debug.Log(
            "<color=#00FF88>" +
            "[FLOW-05] SwitchState(SecondBurstState) 已调用" +
            "</color>"
        );


    }

    

    // =========================================
    // Exit
    // =========================================

    public void Exit()
    {
#if UNITY_EDITOR // TASK08
        Task08Trace.Log(player, "SecondAimState.Exit");
#endif // TASK08
        if (player != null && player.secondBurstCamera)
            player.secondBurstCamera.EndSecondAim();
        initialized = false;

        // =====================================
        // 隐藏 StartPoint
        // =====================================

        if (startPointObject != null)
        {
            startPointObject.gameObject.SetActive(false);
        }

        // =====================================
        // 隐藏 EndPoint
        // =====================================

        if (endPointObject != null)
        {
            endPointObject.gameObject.SetActive(false);
        }

        // =====================================
        // 删除直线
        // =====================================

        if (straightLine != null)
        {
            Object.Destroy(straightLine.gameObject);
            straightLine = null;
        }

        // =====================================
        // 鼠标恢复
        // =====================================

#if UNITY_EDITOR // TASK08
        Task08Trace.Log(player, "Cursor.BeforeLock");
#endif // TASK08
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
#if UNITY_EDITOR // TASK08
        Task08Trace.Log(player, "Cursor.AfterLock");
#endif // TASK08

        // =====================================
        // 下一轮必须重新收到 true
        // =====================================

        overlayReady = false;
        overlay = null;
        startPointObject = null;
        endPointObject = null;
        hasStartPoint = false;
        hasEndPoint = false;


        Debug.Log(
           "退出来了 1111"
        );
    }
}