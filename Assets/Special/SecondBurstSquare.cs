using UnityEngine;

// =========================================
// SecondBurstSquare
//
// 只负责：
// 把中心数据源给出的 Square 尺寸
// 应用到自己的 RectTransform。
//
// 不负责：
// 1. Screen 尺寸
// 2. Overlay 尺寸
// 3. Material
// 4. Shader Property
// 5. SquareSize 计算
// =========================================

public class SecondBurstSquare : MonoBehaviour
{
    [Header("统一尺寸数据源")]
    [SerializeField]
    private SecondBurstViewport viewport;


    private RectTransform squareRect;


    public RectTransform SquareRect =>
        squareRect;


    private void Awake()
    {
        squareRect =
            GetComponent<RectTransform>();


        if (viewport == null)
        {
            viewport =
                FindFirstObjectByType<
                    SecondBurstViewport
                >();
        }


        if (squareRect == null)
        {
            Debug.LogError(
                "[SecondBurstSquare] " +
                "RectTransform = NULL"
            );
        }


        if (viewport == null)
        {
            Debug.LogError(
                "[SecondBurstSquare] " +
                "SecondBurstViewport = NULL"
            );
        }
    }


    private void LateUpdate()
    {
        UpdateSquare();
    }


    private void UpdateSquare()
    {
        if (squareRect == null)
            return;

        if (viewport == null)
            return;


        squareRect.anchorMin =
            new Vector2(
                0.5f,
                0.5f
            );


        squareRect.anchorMax =
            new Vector2(
                0.5f,
                0.5f
            );


        squareRect.pivot =
            new Vector2(
                0.5f,
                0.5f
            );


        squareRect.anchoredPosition =
            Vector2.zero;


        squareRect.sizeDelta =
            viewport.SquareSize;
    }
}