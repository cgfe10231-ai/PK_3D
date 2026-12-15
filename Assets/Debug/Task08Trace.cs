// =========================================
// 功能：TASK-08 临时逐帧旋转诊断，仅编辑器使用。
// 使用位置：状态、身体转向和 MouseLook 日志点以及主镜头渲染前，不挂载。
// 负责：顺序记录只读快照，由 CodexUnityLogMirror 保存。
// 不负责：输入驱动、姿态写入、状态切换、曲线推进或复现操作。
// =========================================
#if UNITY_EDITOR
using UnityEngine;
using System.Globalization;

internal static class Task08Trace
{
    static int sequence;
    static PlayerController tracked;
    static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void StartTrace()
    {
        sequence = 0;
        tracked = null;
        Camera.onPreCull -= BeforeRender;
        Camera.onPreCull += BeforeRender;
    }

    static void BeforeRender(Camera camera)
    {
        if (tracked && camera == Camera.main)
            Log(tracked, "MainCamera.PreCull");
    }

    static string V(Vector3 v) => v.ToString("G9", Inv);
    static string Q(Quaternion q) => q.ToString("G9", Inv);
    static float Yaw(Vector3 v) => v.x*v.x + v.z*v.z <= 1e-10f
        ? float.NaN : Mathf.Atan2(v.x, v.z) * Mathf.Rad2Deg;

    internal static void Log(PlayerController p, string evt, string data = "")
    {
        if (!p) return;
        tracked = p;
        Transform b = p.transform;
        Vector3 flat = b.forward;
        flat.y = 0f;
        Camera cam = Camera.main;
        Transform c = cam ? cam.transform : null;
        var turn = p.GetComponent<SecondBurstBodyTurn>();
        string color = evt.StartsWith("Mouse") ? "#4BDFFF" :
            evt.StartsWith("Turn") ? "#FFBC55" :
            evt.StartsWith("Main") ? "#88EE99" : "#E596FF";
        string cameraData = c
            ? $"camera={Q(c.rotation)} local={Q(c.localRotation)} camForward={V(c.forward)} pitch={Mathf.DeltaAngle(0f,c.localEulerAngles.x):R}"
            : "camera=missing";
        string state = p.StateMachine?.currentState?.GetType().Name ?? "none";
        string text = $"<color={color}>[TASK08]</color> seq={++sequence} frame={Time.frameCount} time={Time.time:R} unscaled={Time.unscaledTime:R} dt={Time.deltaTime:R} evt={evt} state={state} pos={V(b.position)} body={Q(b.rotation)} flat={V(flat.normalized)} yaw={Yaw(flat):R} {cameraData} cursor={Cursor.lockState} visible={Cursor.visible} focus={Application.isFocused} owns={(turn && turn.IsOwningYaw)} {data}";
        Debug.LogFormat(LogType.Log, LogOption.NoStacktrace, null, "{0}", text);
    }

    internal static void Curve(PlayerController p, SecondBezierAim curve, float duration)
    {
        Vector3 a = curve.GetStartPoint(), b = curve.GetEndPoint(), c = curve.GetControlPoint();
        Log(p, "Curve.Start", $"duration={duration:R} A={V(a)} B={V(b)} C={V(c)} d0={V(curve.GetDirection(0f))} d1={V(curve.GetDirection(1f))} yawBC={Yaw(b-c):R} yawCB={Yaw(c-b):R}");
    }

    internal static void Tangent(PlayerController p, float t, Vector3 d)
    {
        float target = Yaw(d);
        Log(p, "Curve.Sample", $"t={t:R} direction={V(d)} target={target:R} bodyMinusTarget={Mathf.DeltaAngle(target,Yaw(p.transform.forward)):R}");
    }

    internal static void Mouse(PlayerController p, SecondBurstBodyTurn turn, bool locked,
        bool handoff, float pitch, float sensitivity)
    {
        string input = $"axisX={Input.GetAxis("Mouse X"):R} axisY={Input.GetAxis("Mouse Y"):R} rawX={Input.GetAxisRaw("Mouse X"):R} rawY={Input.GetAxisRaw("Mouse Y"):R}";
        string flags = $"player={p != null} machine={p != null && p.StateMachine != null} burst={p != null && p.StateMachine?.currentState is SecondBurstState} component={turn != null} enabled={turn != null && turn.isActiveAndEnabled}";
        string skipped = locked ? "mouseX=NA mouseY=NA writeH=False writeV=False" : "";
        Log(p, "MouseLook.Update", $"{flags} locked={locked} handoff={handoff} beforeX={pitch:R} sensitivity={sensitivity:R} {input} {skipped}");
    }
}
#endif
