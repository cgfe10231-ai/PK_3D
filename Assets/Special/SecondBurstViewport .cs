// 第二段幕布  直接抓当前屏幕尺寸  统一拿数据  
using UnityEngine;
using UnityEngine.UI;

// =========================================
// SecondBurstViewport
//
// 第二段 UI 的唯一尺寸数据源
//
// 负责：
// 1. Game View 宽高
// 2. Game View Aspect
// 3. SecondBurstOverlay 实际 UI 尺寸
// 4. _SquareSize
// 5. 最终 Square UI 尺寸
//
// 其他脚本不再自己抓这些数据。
// =========================================

public class SecondBurstViewport : MonoBehaviour
{
    [Header("SecondBurstOverlay")]
    [SerializeField]
    private RectTransform overlayRect;


    [Header("遮罩 Image")]
    [SerializeField]
    private Image maskImage;


    [Header("Shader Material")]
    [SerializeField]
    private Material overlayMaterial;


    [Header("Shader Property")]
    [SerializeField]
    private string aspectProperty =
        "_Aspect";

    [SerializeField]
    private string squareSizeProperty =
        "_SquareSize";


    // =========================================
    // Game View
    // =========================================

    public int GameViewWidth
    {
        get;
        private set;
    }


    public int GameViewHeight
    {
        get;
        private set;
    }


    public float GameViewAspect
    {
        get;
        private set;
    }


    // =========================================
    // Overlay UI 尺寸
    // =========================================

    public float OverlayWidth
    {
        get;
        private set;
    }


    public float OverlayHeight
    {
        get;
        private set;
    }


    public float OverlayAspect
    {
        get;
        private set;
    }


    // =========================================
    // Square
    // =========================================

    public float SquareSize01
    {
        get;
        private set;
    }


    public float SquarePixelSize
    {
        get;
        private set;
    }


    public Vector2 SquareSize
    {
        get;
        private set;
    }


    // =========================================
    // 初始化
    // =========================================

    private void Awake()
    {
        Refresh();
    }


    private void Update()
    {
        Refresh();
    }


    // =========================================
    // 唯一尺寸刷新入口
    // =========================================

    public void Refresh()
    {
        // =====================================
        // 1. Game View
        // =====================================

        GameViewWidth =
            Screen.width;

        GameViewHeight =
            Screen.height;


        if (GameViewHeight > 0)
        {
            GameViewAspect =
                (float)GameViewWidth /
                GameViewHeight;
        }
        else
        {
            GameViewAspect =
                1f;
        }


        // =====================================
        // 2. Overlay 实际 UI 尺寸
        // =====================================

        if (overlayRect != null)
        {
            OverlayWidth =
                overlayRect.rect.width;

            OverlayHeight =
                overlayRect.rect.height;


            if (OverlayHeight > 0f)
            {
                OverlayAspect =
                    OverlayWidth /
                    OverlayHeight;
            }
            else
            {
                OverlayAspect =
                    1f;
            }
        }


        // =====================================
        // 3. 从唯一 Material 取得 SquareSize
        // =====================================

        if (
            overlayMaterial != null &&
            overlayMaterial.HasProperty(
                squareSizeProperty
            )
        )
        {
            SquareSize01 =
                overlayMaterial.GetFloat(
                    squareSizeProperty
                );
        }


        // =====================================
        // 4. 计算 Square UI 尺寸
        //
        // Shader 的正方形是以高度为基准
        // =====================================

        SquarePixelSize =
            OverlayHeight *
            SquareSize01;


        SquareSize =
            new Vector2(
                SquarePixelSize,
                SquarePixelSize
            );


        // =====================================
        // 5. 给 Shader 传入真实比例
        //
        // 删除 Shader 里的 420 / 356
        // =====================================

        if (
            overlayMaterial != null &&
            overlayMaterial.HasProperty(
                aspectProperty
            )
        )
        {
            overlayMaterial.SetFloat(
                aspectProperty,
                GameViewAspect
            );
        }


        // =====================================
        // 6. 同步 Image Material
        // =====================================

        if (
            maskImage != null &&
            maskImage.material != overlayMaterial
        )
        {
            maskImage.material =
                overlayMaterial;
        }


        if (
    Mathf.Abs(
        GameViewAspect -
        OverlayAspect
    ) > 0.01f
)
        {
            Debug.LogWarning(
                "[SecondBurstViewport] " +
                $"GameView Aspect = {GameViewAspect:F4}, " +
                $"Overlay Aspect = {OverlayAspect:F4}，" +
                "两者不一致。请检查 Canvas / RectTransform 拉伸。"
            );
        }
    }
}