using UnityEngine;

// =========================================
// 第二段贝塞尔曲线
//
// 职责：
// 1. 接收 World A / B
// 2. 计算控制点
// 3. 建立贝塞尔曲线
// 4. 建立曲线弧长表
// 5. 根据参数 t 查询曲线位置
// 6. 根据曲线距离查询曲线位置
// 7. 根据参数 t / 距离查询切线方向
//
// 不负责：
// 1. 玩家移动
// 2. CharacterController.Move()
// 3. MomentumVelocity
// 4. StateMachine
// =========================================

public class SecondBezierAim : MonoBehaviour
{
    // =========================================
    // 弧线高度
    // =========================================

    // [Header("Arc")]
    // [SerializeField]
    // private float arcHeight = 4f;

    [Header("Horizontal Bend")]
    [Tooltip("水平弯曲强度：0 为 AB 中点，1 为先沿玩家左右方向转弯的参考点。")]
    [SerializeField, Range(0f, 1f)]
    private float horizontalBendStrength = 0.8f;


    // =========================================
    // 弧长采样
    // =========================================

    [Header("Arc Length")]
    [SerializeField]
    private int arcLengthSampleCount = 100;


    // =========================================
    // 曲线数据
    // =========================================

    private Vector3 startPoint;
    private Vector3 endPoint;
    private Vector3 controlPoint;


    // =========================================
    // 弧长表
    // =========================================

    private float[] sampleParameters;
    private float[] sampleDistances;

    private float curveLength;


    // =========================================
    // 曲线是否准备完成
    // =========================================

    private bool curveReady;


    // =========================================
    // 对外状态
    // =========================================

    public bool IsComplete =>
        curveReady;


    public float CurveLength =>
        curveLength;


    // =========================================
    // 建立曲线
    // =========================================

    public void BeginCurve(
        Vector3 start,
        Vector3 end
    )
    {
        BeginCurve(start, end, null);
    }

    internal void BeginCurve(
        Vector3 start,
        Vector3 end,
        float? signedBendFactor
    )
    {
        Debug.Log(
            "<color=#00FFFF>" +
            "[SecondBezier] CURVE CALCULATION START" +
            "</color>"
        );


        // =====================================
        // 保存 A / B
        // =====================================

        startPoint = start;
        endPoint = end;


        // =====================================
        // 计算控制点
        // =====================================

        // CalculateControlPoint();
        CalculateControlPoint(signedBendFactor);


        // =====================================
        // 建立弧长表
        // =====================================

        BuildArcLengthTable();


        // =====================================
        // 曲线完整准备完成
        // =====================================

        curveReady = true;


        Debug.Log(
            "<color=#00FF88>" +
            "[SecondBezier] CURVE READY" +
            "</color>"
        );


        Debug.Log(
            $"[SecondBezier] " +
            $"Start = {startPoint}"
        );


        Debug.Log(
            $"[SecondBezier] " +
            $"Control = {controlPoint}"
        );


        Debug.Log(
            $"[SecondBezier] " +
            $"End = {endPoint}"
        );


        Debug.Log(
            $"[SecondBezier] " +
            $"Curve Length = {curveLength:F3}"
        );
    }


    // =========================================
    // 计算控制点
    // =========================================

    // private void CalculateControlPoint()
    private void CalculateControlPoint(float? signedBendFactor)
    {
        Vector3 middle =
            (startPoint + endPoint) * 0.5f;


        // controlPoint =
        //     middle +
        //     Vector3.up *
        //     arcHeight;

        Vector3 horizontalDelta = endPoint - startPoint;
        horizontalDelta.y = 0f;

        if (signedBendFactor.HasValue)
        {
            float bendFactor = Mathf.Abs(signedBendFactor.Value);
            float effectiveBendStrength = horizontalBendStrength * bendFactor;
            float horizontalChordLength = horizontalDelta.magnitude;
            float horizontalOffset = horizontalChordLength * 0.5f * effectiveBendStrength;

            Vector3 lateralDirection =
                Vector3.Cross(Vector3.up, horizontalDelta).normalized *
                Mathf.Sign(signedBendFactor.Value);

            controlPoint = middle + lateralDirection * horizontalOffset;
        }
        else
        {
            // 原双参数调用没有幕布间距，沿用 TASK-01 的控制点构造。
            Vector3 right = transform.right;
            right.y = 0f;
            right.Normalize();

            Vector3 turnReference =
                startPoint + right * Vector3.Dot(horizontalDelta, right);

            controlPoint = Vector3.Lerp(
                middle,
                turnReference,
                horizontalBendStrength
            );
        }

        controlPoint.y = (startPoint.y + endPoint.y) * 0.5f;
    }


    // =========================================
    // 建立弧长表
    //
    // 参数：
    // t = 0 → 起点
    // t = 1 → 终点
    //
    // 得到：
    // t → 累计距离
    // =========================================

    private void BuildArcLengthTable()
    {
        int count =
            Mathf.Max(
                2,
                arcLengthSampleCount
            );


        sampleParameters =
            new float[count];


        sampleDistances =
            new float[count];


        curveLength = 0f;


        Vector3 previous =
            Evaluate(0f);


        sampleParameters[0] =
            0f;


        sampleDistances[0] =
            0f;


        for (int i = 1; i < count; i++)
        {
            float t =
                i /
                (float)(count - 1);


            Vector3 current =
                Evaluate(t);


            curveLength +=
                Vector3.Distance(
                    previous,
                    current
                );


            sampleParameters[i] =
                t;


            sampleDistances[i] =
                curveLength;


            previous =
                current;
        }


        Debug.Log(
            $"[SecondBezier] " +
            $"Arc Length Table Built | " +
            $"Samples = {count} | " +
            $"Length = {curveLength:F3}"
        );
    }


    // =========================================
    // 参数 t
    // ↓
    // 曲线位置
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
    // 曲线距离
    // ↓
    // 参数 t
    // =========================================

    public float DistanceToT(float distance)
    {
        if (!curveReady &&
            sampleDistances == null)
        {
            return 0f;
        }


        if (curveLength <= 0.0001f)
        {
            return 0f;
        }


        distance =
            Mathf.Clamp(
                distance,
                0f,
                curveLength
            );


        // =====================================
        // 距离刚好在两端
        // =====================================

        if (distance <= 0f)
        {
            return 0f;
        }


        if (distance >= curveLength)
        {
            return 1f;
        }


        // =====================================
        // 二分搜索所在区间
        // =====================================

        int low = 0;
        int high =
            sampleDistances.Length - 1;


        while (low <= high)
        {
            int middle =
                (low + high) / 2;


            if (sampleDistances[middle] < distance)
            {
                low = middle + 1;
            }
            else
            {
                high = middle - 1;
            }
        }


        int upperIndex =
            Mathf.Clamp(
                low,
                1,
                sampleDistances.Length - 1
            );


        int lowerIndex =
            upperIndex - 1;


        float lowerDistance =
            sampleDistances[lowerIndex];


        float upperDistance =
            sampleDistances[upperIndex];


        float range =
            upperDistance -
            lowerDistance;


        if (range <= 0.0001f)
        {
            return sampleParameters[
                lowerIndex
            ];
        }


        float interpolation =
            (distance -
             lowerDistance) /
            range;


        return Mathf.Lerp(
            sampleParameters[lowerIndex],
            sampleParameters[upperIndex],
            interpolation
        );
    }


    // =========================================
    // 曲线距离
    // ↓
    // 曲线位置
    // =========================================

    public Vector3 EvaluateByDistance(
        float distance
    )
    {
        float t =
            DistanceToT(distance);


        return Evaluate(t);
    }


    // =========================================
    // t
    // ↓
    // 曲线切线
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


        if (tangent.sqrMagnitude <= 0.0001f)
        {
            return Vector3.zero;
        }


        return tangent.normalized;
    }


    // =========================================
    // 距离
    // ↓
    // 曲线切线
    // =========================================

    public Vector3 GetDirectionByDistance(
        float distance
    )
    {
        float t =
            DistanceToT(distance);


        return GetDirection(t);
    }


    // =========================================
    // 数据读取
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