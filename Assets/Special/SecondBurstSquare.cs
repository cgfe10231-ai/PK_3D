using UnityEngine;
using UnityEngine.UI;
// 幕布
public class SecondBurstSquare : MonoBehaviour
{
    [Header("Overlay")]
    public RectTransform overlay;

    [Header("Material")]
    public Material overlayMaterial;

    [Header("Shader Property")]
    public string squareSizeProperty = "_SquareSize";

    private RectTransform squareRect;

    public RectTransform SquareRect =>
    squareRect;

    private void Awake()
    {
        squareRect = GetComponent<RectTransform>();

        if(overlay == null)
        {
            Transform parent = transform.parent;

            if(parent != null)
            {
                overlay =
                    parent.GetComponent<RectTransform>();
            }
        }
    }

    private void Start()
    {
        UpdateSquare();
    }

    private void Update()
    {
        UpdateSquare();
    }

    private void UpdateSquare()
    {
        if(squareRect == null)
            return;

        if(overlay == null)
            return;

        if(overlayMaterial == null)
            return;

        if(!overlayMaterial.HasProperty(squareSizeProperty))
            return;

        float squareSize =
            overlayMaterial.GetFloat(
                squareSizeProperty
            );

        float overlayWidth =
            overlay.rect.width;

        float overlayHeight =
            overlay.rect.height;

        /*
         * Shader 中：
         *
         * centered.x *= aspect
         *
         * 所以 Shader 的正方形
         * 实际是按照屏幕高度作为基准。
         */

        float squarePixelSize =
            overlayHeight * squareSize;

        squareRect.anchorMin =
            new Vector2(0.5f, 0.5f);

        squareRect.anchorMax =
            new Vector2(0.5f, 0.5f);

        squareRect.pivot =
            new Vector2(0.5f, 0.5f);

        squareRect.anchoredPosition =
            Vector2.zero;

        squareRect.sizeDelta =
            new Vector2(
                squarePixelSize,
                squarePixelSize
            );
    }
}