using UnityEngine;

// =========================================
// 第二段贝塞尔曲线可视化  只是第二段  不是第一段的视觉曲线  
//
// 挂载对象：
// Player/SecondBezierVisualizer
//
// 职责：
// 1. 读取 SecondBezierAim
// 2. 采样贝塞尔曲线
// 3. 交给 LineRenderer 绘制
//
// 不负责：
// 1. 计算贝塞尔
// 2. 坐标转换
// 3. 玩家移动
// 4. StateMachine
// 5. Overlay
// =========================================

[RequireComponent(typeof(LineRenderer))]
public class SecondBezierVisualizer : MonoBehaviour
{
    // =========================================
    // 贝塞尔数据来源
    // =========================================

    [Header("Bezier")]
    [SerializeField]
    private SecondBezierAim bezierAim;


    // =========================================
    // 曲线采样数量
    // =========================================

    [Header("Visual")]
    [SerializeField]
    private int segmentCount = 32;


    // =========================================
    // 线宽
    // =========================================

    [SerializeField]
    private float lineWidth = 0.06f;


    // =========================================
    // LineRenderer
    // =========================================

    private LineRenderer lineRenderer;


    // =========================================
    // Awake
    // =========================================

    private void Awake()
    {
        lineRenderer =
            GetComponent<LineRenderer>();

        ConfigureLineRenderer();

        lineRenderer.enabled = false;
    }


    // =========================================
    // Update
    // =========================================

    private void Update()
    {
        if (bezierAim == null)
        {
            lineRenderer.enabled = false;
            return;
        }

        if (!bezierAim.IsComplete)
        {
            lineRenderer.enabled = false;
            return;
        }

        DrawCurve();
    }


    // =========================================
    // 配置 LineRenderer
    // =========================================

    private void ConfigureLineRenderer()
    {
        lineRenderer.useWorldSpace = true;

        lineRenderer.positionCount = 0;

        lineRenderer.startWidth =
            lineWidth;

        lineRenderer.endWidth =
            lineWidth;

        lineRenderer.widthMultiplier = 1f;

        lineRenderer.alignment =
            LineAlignment.View;

        lineRenderer.textureMode =
            LineTextureMode.Stretch;

        lineRenderer.numCapVertices = 4;
        lineRenderer.numCornerVertices = 4;
    }


    // =========================================
    // 绘制贝塞尔曲线
    // =========================================

    private void DrawCurve()
    {
        int count =
            Mathf.Max(
                2,
                segmentCount
            );

        lineRenderer.positionCount =
            count;

        for (int i = 0; i < count; i++)
        {
            float t =
                i /
                (float)(count - 1);

            Vector3 position =
                bezierAim.Evaluate(t);

            lineRenderer.SetPosition(
                i,
                position
            );
        }

        lineRenderer.enabled = true;
    }
}