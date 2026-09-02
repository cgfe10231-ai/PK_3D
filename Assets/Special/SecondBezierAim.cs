using UnityEngine;

// 第二段 Bézier 弧线
//
// 负责：
// 1. 接收已经确定的 A 点
// 2. 接收已经确定的 B 点
// 3. 计算控制点
// 4. 让 A → B 的直线弯成 Bézier
// 5. 提供曲线位置与方向
//
// 不负责：
// 1. 左键输入
// 2. A/B 点选择
// 3. 画直线
// 4. 幕布
// 5. FOV
// 6. 玩家移动

public class SecondBezierAim : MonoBehaviour
{
    [Header("Arc")]
    public float arcHeight = 4f;

    [Header("Curve Expand")]
    public float curveExpandDuration = 0.25f;


    private Vector3 startPoint;
    private Vector3 endPoint;
    private Vector3 controlPoint;


    private bool curveExpanding;
    private bool curveExpanded;


    public bool IsCurveExpanding =>
        curveExpanding;


    public bool IsComplete =>
        curveExpanded;


    // =========================================
    // 开始 Bézier
    // =========================================

    public void BeginCurve(
        Vector3 start,
        Vector3 end
    )
    {
        startPoint = start;
        endPoint = end;


        CalculateControlPoint();


        curveExpanding = true;
        curveExpanded = false;


        Debug.Log(
            "<color=#00FFFF>" +
            "[SecondBezier] START CURVE EXPANSION" +
            "</color>"
        );
    }


    // =========================================
    // 每帧展开
    // =========================================

    private void Update()
    {
        if(!curveExpanding)
            return;


        float expandAmount =
            Mathf.Clamp01(
                curveExpandDuration <= 0f
                ? 1f
                : Time.unscaledDeltaTime /
                  curveExpandDuration
            );


        // 这里暂时只推进状态。
        // 后面 SecondBurstState
        // 会直接读取 Evaluate(t)。

        curveExpanding = false;
        curveExpanded = true;


        Debug.Log(
            "<color=#00FFFF>" +
            "[SecondBezier] CURVE READY" +
            "</color>"
        );
    }


    // =========================================
    // 控制点
    // =========================================

    private void CalculateControlPoint()
    {
        Vector3 middle =
            (startPoint + endPoint) *
            0.5f;


        controlPoint =
            middle +
            Vector3.up *
            arcHeight;
    }


    // =========================================
    // Bézier位置
    // =========================================

    public Vector3 Evaluate(float t)
    {
        t =
            Mathf.Clamp01(t);


        float u =
            1f - t;


        return
            u * u * startPoint
            +
            2f * u * t * controlPoint
            +
            t * t * endPoint;
    }


    // =========================================
    // Bézier方向
    // =========================================

    public Vector3 GetDirection(float t)
    {
        t =
            Mathf.Clamp01(t);


        float u =
            1f - t;


        Vector3 tangent =
            2f * u *
            (controlPoint - startPoint)
            +
            2f * t *
            (endPoint - controlPoint);


        return tangent.normalized;
    }


    // =========================================
    // 获取数据
    // =========================================

    public Vector3 GetStartPoint()
    {
        return startPoint;
    }


    public Vector3 GetEndPoint()
    {
        return endPoint;
    }


    public Vector3 GetControlPoint()
    {
        return controlPoint;
    }
}