using UnityEngine;
using UnityEngine.UI;

// =========================================
// 第二段瞄准
// =========================================

public class SecondAimState : IPlayerState
{
    private PlayerController player;

    private SecondBurstOverlay overlay;

    private RectTransform startPointObject;
    private RectTransform endPointObject;

    private Vector2 startPoint;
    private Vector2 endPoint;

    private bool hasStartPoint;
    private bool hasEndPoint;

    private bool overlayReady;

    private Image straightLine;

    private bool initialized;
    private Sprite whiteSprite;

    public SecondAimState(PlayerController player)
    {
        this.player = player;
    }

    public void SetOverlayReady(bool value)
    {
        overlayReady = value;

        Debug.Log(
            $"<color=#FFD700>" +
            $"[SecondAim] OverlayReady = {overlayReady}" +
            $"</color>"
        );
    }

    public void Enter()
    {
        initialized = false;

        if (!overlayReady)
        {
            Debug.LogError(
                "[SecondAim] " +
                "没有收到 SecondBurstOverlay 的 bool=true，" +
                "禁止开始第二段瞄准！"
            );
            return;
        }

        overlay = player.secondBurstOverlay;

        if (overlay == null)
        {
            Debug.LogError(
                "[SecondAim] " +
                "player.secondBurstOverlay = NULL"
            );
            return;
        }

        RectTransform squareRect = overlay.SquareRect;

        if (squareRect == null)
        {
            Debug.LogError(
                "[SecondAim] " +
                "SecondBurstOverlay/SquareImage RectTransform = NULL"
            );
            return;
        }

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

        startPointObject = startTransform.GetComponent<RectTransform>();
        endPointObject = endTransform.GetComponent<RectTransform>();

        PreparePointVisual(startPointObject);
        PreparePointVisual(endPointObject);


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
        // 修订 1：把两个点的坐标系与锚点固定为 Overlay 中心
        // =====================================
        ConfigurePoint(startPointObject);
        ConfigurePoint(endPointObject);

        hasStartPoint = false;
        hasEndPoint = false;

        startPoint = Vector2.zero;
        endPoint = Vector2.zero;

        startPointObject.gameObject.SetActive(false);
        endPointObject.gameObject.SetActive(false);

        CreateStraightLine();

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        initialized = true;

        Debug.Log(
            "<color=#00FFFF>" +
            "[SecondAim] READY → CLICK A" +
            "</color>"
        );
    }

    public void Update()
    {
        if (!initialized)
            return;

        if (!overlayReady)
            return;

        if (overlay == null)
            return;

        // 第一次点击
        if (!hasStartPoint)
        {
            if (
                Input.GetMouseButtonDown(0) &&
                TryGetPointOnSquare(out startPoint)
            )
            {
                hasStartPoint = true;

                startPointObject.anchoredPosition = startPoint;
                startPointObject.gameObject.SetActive(true);


                Debug.Log(
    $"<color=#00FF88>" +
    $"[SecondAim] START POINT SHOW | " +
    $"Active=" +
    $"{startPointObject.gameObject.activeInHierarchy} | " +
    $"Position=" +
    $"{startPointObject.anchoredPosition}" +
    $"</color>"
);

                // 修订 2：确保点在幕布视觉层之上
                startPointObject.SetAsLastSibling();

                Debug.Log(
                    "<color=#00FF88>" +
                    "[SecondAim] START POINT = " +
                    startPoint +
                    "</color>"
                );

                return;
            }
        }

        // 第二次点击
        if (hasStartPoint && !hasEndPoint)
        {
            if (
                Input.GetMouseButtonDown(0) &&
                TryGetPointOnSquare(out endPoint)
            )
            {
                hasEndPoint = true;

                endPointObject.anchoredPosition =
               endPoint;

                endPointObject.gameObject.SetActive(
                    true
                );

                endPointObject.SetAsLastSibling();

                Debug.Log(
                    "<color=#00FF88>" +
                    "[SecondAim] END POINT SHOW | " +
                    "Active=" +
                    endPointObject.gameObject.activeInHierarchy +
                    " | Position=" +
                    endPointObject.anchoredPosition +
                    "</color>"
                );


                // =================================
                // 两个点都已经出现
                // 现在才允许连线
                // =================================

                if (
                    startPointObject.gameObject.activeInHierarchy &&
                    endPointObject.gameObject.activeInHierarchy
                )
                {
                    UpdateStraightLine();


                    Debug.Log(
                        "<color=#FFD700>" +
                        "[SecondAim] START ━━━━━━━━━ END" +
                        "</color>"
                    );
                }

                return;
            }
        }
    }

    private void PreparePointVisual(
       RectTransform point
   )
    {
        if (point == null)
            return;


        // =====================================
        // RectTransform
        // =====================================

        point.anchorMin =
            new Vector2(0.5f, 0.5f);

        point.anchorMax =
            new Vector2(0.5f, 0.5f);

        point.pivot =
            new Vector2(0.5f, 0.5f);

        point.localScale =
            Vector3.one;

        point.localRotation =
            Quaternion.identity;

        point.sizeDelta =
            new Vector2(
                30f,
                30f
            );


        // =====================================
        // Image
        // =====================================

        Image image =
            point.GetComponent<Image>();


        if (image == null)
        {
            image =
                point.gameObject.AddComponent<Image>();
        }


        image.sprite =
            GetWhiteSprite();

        image.color =
            Color.black;

        image.material =
            null;

        image.maskable =
            false;

        image.raycastTarget =
            false;

        image.enabled =
            true;


        // =====================================
        // CanvasRenderer
        // =====================================

        CanvasRenderer renderer =
            point.GetComponent<CanvasRenderer>();


        if (renderer != null)
        {
            renderer.cull =
                false;
        }


        // =====================================
        // CanvasGroup
        // =====================================

        CanvasGroup group =
            point.GetComponent<CanvasGroup>();


        if (group != null)
        {
            group.alpha =
                1f;
        }


        Debug.Log(
            "<color=#FF00FF>" +
            "[SecondAim] POINT CONFIG | " +
            $"Name={point.name} | " +
            $"Size={point.rect.size} | " +
            $"Sprite={(image.sprite != null)}" +
            "</color>"
        );
    }

    private bool TryGetPointOnSquare(out Vector2 position)
    {
        position = Vector2.zero;

        if (overlay == null)
            return false;

        RectTransform squareRect = overlay.SquareRect;

        if (squareRect == null)
            return false;

        Canvas canvas = squareRect.GetComponentInParent<Canvas>();

        if (canvas == null)
        {
            Debug.LogError(
                "[SecondAim] " +
                "SquareImage 找不到 Canvas"
            );
            return false;
        }

        Camera cam = null;

        if (canvas.renderMode != RenderMode.ScreenSpaceOverlay)
        {
            cam = canvas.worldCamera;
        }

        Vector2 squareLocalPoint;

        if (
            !RectTransformUtility.ScreenPointToLocalPointInRectangle(
                squareRect,
                Input.mousePosition,
                cam,
                out squareLocalPoint
            )
        )
        {
            return false;
        }

        if (!squareRect.rect.Contains(squareLocalPoint))
        {
            return false;
        }

        RectTransform overlayRect = overlay.GetComponent<RectTransform>();

        if (overlayRect == null)
            return false;

        Vector2 overlayLocalPoint;

        if (
            !RectTransformUtility.ScreenPointToLocalPointInRectangle(
                overlayRect,
                Input.mousePosition,
                cam,
                out overlayLocalPoint
            )
        )
        {
            return false;
        }

        position = overlayLocalPoint;

        return true;
    }

    private Sprite GetWhiteSprite()
    {
        if (whiteSprite != null)
            return whiteSprite;


        whiteSprite =
            Sprite.Create(
                Texture2D.whiteTexture,
                new Rect(
                    0f,
                    0f,
                    1f,
                    1f
                ),
                new Vector2(
                    0.5f,
                    0.5f
                ),
                1f
            );


        whiteSprite.name =
            "SecondAimPointSprite";


        return whiteSprite;
    }

    // =========================================
    // 修订 4：替换为重构后的 CreateStraightLine
    // 包含 Sprite 生成与正确的渲染层级控制
    // =========================================
    private void CreateStraightLine()
    {
        if (straightLine != null)
        {
            Object.Destroy(straightLine.gameObject);
            straightLine = null;
        }

        GameObject lineObject = new GameObject(
            "SecondAimStraightLine",
            typeof(RectTransform),
            typeof(Image)
        );

        lineObject.transform.SetParent(overlay.transform, false);

        straightLine = lineObject.GetComponent<Image>();
        straightLine.raycastTarget = false;

        // 使用 Unity 默认纯白纹理动态构建 1x1 Sprite
        Sprite lineSprite = Sprite.Create(
            Texture2D.whiteTexture,
            new Rect(0f, 0f, 1f, 1f),
            new Vector2(0.5f, 0.5f),
            1f
        );

        straightLine.sprite = lineSprite;
        straightLine.type = Image.Type.Simple;

        RectTransform lineRect = straightLine.rectTransform;

        lineRect.anchorMin = new Vector2(0.5f, 0.5f);
        lineRect.anchorMax = new Vector2(0.5f, 0.5f);
        lineRect.pivot = new Vector2(0f, 0.5f);

        lineRect.anchoredPosition = Vector2.zero;
        lineRect.localRotation = Quaternion.identity;
        lineRect.sizeDelta = new Vector2(0f, 4f);

        straightLine.enabled = false;

        // 显示在 SquareImage 上层
        lineObject.transform.SetAsLastSibling();
    }

    // =========================================
    // 修订 5：更新直线，增加微小长度的防护拦截
    // =========================================
    private void UpdateStraightLine()
    {
        if (straightLine == null)
            return;

        RectTransform lineRect = straightLine.rectTransform;

        Vector2 direction = endPoint - startPoint;
        float length = direction.magnitude;

        if (length <= 0.001f)
        {
            straightLine.enabled = false;
            return;
        }

        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;

        lineRect.anchoredPosition = startPoint;
        lineRect.sizeDelta = new Vector2(length, 4f);
        lineRect.localRotation = Quaternion.Euler(0f, 0f, angle);

        straightLine.enabled = true;

        Debug.Log(
            "<color=#00FFFF>" +
            "[SecondAim] 直线已显示" +
            $" Length = {length}" +
            $" Angle = {angle}" +
            "</color>"
        );
    }

    // =========================================
    // 修订 6：用于统一重置 Point 的锚点坐标系
    // =========================================
    private void ConfigurePoint(RectTransform point)
    {
        point.anchorMin = new Vector2(0.5f, 0.5f);
        point.anchorMax = new Vector2(0.5f, 0.5f);
        point.pivot = new Vector2(0.5f, 0.5f);
    }

    private void FinishAim()
    {
        Vector2 direction = endPoint - startPoint;

        if (direction.sqrMagnitude <= 0.0001f)
        {
            Debug.LogWarning(
                "[SecondAim] " +
                "StartPoint 与 EndPoint 重合，" +
                "无法确定方向"
            );

            hasEndPoint = false;

            endPointObject.gameObject.SetActive(false);

            if (straightLine != null)
            {
                straightLine.enabled = false;
            }

            return;
        }

        direction = direction.normalized;

        Debug.Log(
            $"<color=#00FFFF>" +
            $"[SecondAim] FINAL DIRECTION = " +
            $"{direction}" +
            $"</color>"
        );

        initialized = false;

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        if (overlay == null)
        {
            Debug.LogError(
                "[SecondAim] " +
                "overlay == NULL，" +
                "无法返回瞄准结果"
            );

            return;
        }

        overlay.ReceiveAimResult(
            startPoint,
            endPoint,
            direction
        );
    }

    public void Exit()
    {
        initialized = false;

        if (startPointObject != null)
        {
            startPointObject.gameObject.SetActive(false);
        }

        if (endPointObject != null)
        {
            endPointObject.gameObject.SetActive(false);
        }

        if (straightLine != null)
        {
            Object.Destroy(straightLine.gameObject);
            straightLine = null;
        }

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        overlayReady = false;

        overlay = null;
        startPointObject = null;
        endPointObject = null;
    }
}