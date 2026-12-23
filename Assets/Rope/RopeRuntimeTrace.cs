// 功能：临时记录基础绳和转向绳的逐帧运行证据。
// 使用位置：PlayerInput、RopeStateMachine、摆荡与转向运动节点、PlayerMotor，无需挂载。
// 负责：按实际接入的绳索类型保存事件顺序、运行配置、输入与位移原始数据。
// 不负责：输入判定、运动计算、状态决策、参数修改或自动复现。
using System;
using System.IO;
using System.Text;
using UnityEngine;

internal static class RopeRuntimeTrace
{
    private static StreamWriter writer;
    private static string path;
    private static int sequence;
    private static int lastFlush;
    internal static bool Active => writer != null;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Reset()
    {
        Stop();
        Application.quitting -= Stop;
        Application.quitting += Stop;
    }

    private static int releaseFrame = -1;
    private static readonly System.Collections.Generic.Dictionary<string, int> stacks = new();
    internal static void EndConnection() { if (Active) releaseFrame = Time.frameCount; }
    internal static void BeginConnection(RopeController rope, IRopeState state)
    {
        string group = state is RopeSwingState ? "A" : state is RopeSteeringState ? "B" : null;
        if (group != null)
        {
            var input = rope.player.inputData;
            releaseFrame = -1;
            stacks.Clear();
            Stop();
            try
            {
                string folder = Path.Combine(Application.persistentDataPath, "RopeDiagnostics");
                Directory.CreateDirectory(folder);
                path = Path.Combine(folder, $"{group}-{DateTime.UtcNow:yyyyMMdd-HHmmss-fffffff}.tsv");
                writer = new StreamWriter(new FileStream(path, FileMode.CreateNew, FileAccess.Write,
                    FileShare.Read, 65536), new UTF8Encoding(false), 65536);
                sequence = 0;
                lastFlush = Time.frameCount;
                writer.WriteLine("seq\tframeCount\tdeltaTime\tevent\tfields");
                Line("Start", $"group={group} scene={input.gameObject.scene.name} unity={Application.unityVersion} timeScale={Time.timeScale:G9}");
                Debug.Log($"<color=#59D9FF>[RopeTrace] {group} 开始记录 {path}</color>");
            }
            catch (Exception e) { Fail(e); }
        }
        InputFrame(rope);
    }

    internal static void Sample(PlayerInput input)
    {
        if (Active && releaseFrame >= 0 && Time.frameCount > releaseFrame)
            Stop();
        if (!Active) return;
        if (Time.frameCount - lastFlush >= 60)
        {
            try { writer.Flush(); lastFlush = Time.frameCount; }
            catch (Exception e) { Fail(e); }
        }
        Line("PlayerInput.Update", $"moveX={input.moveInput.x:G9} moveY={input.moveInput.y:G9}");
    }

    private static void Fail(Exception error)
    {
        var failed = writer;
        writer = null;
        Debug.LogError($"<color=#FF6655>[RopeTrace] 写入失败 {path} {error}</color>");
        try { failed?.Dispose(); }
        catch (Exception closeError) { Debug.LogError($"<color=#FF6655>[RopeTrace] {closeError}</color>"); }
    }

    private static void Stop()
    {
        if (!Active) return;
        try
        {
            Line("Stop", $"previousEvents={sequence}");
            if (!Active) return;
            writer.Dispose();
            writer = null;
            Debug.Log($"<color=#70EF91>[RopeTrace] 已保存 {path}</color>");
        }
        catch (Exception e) { Fail(e); }
    }

    internal static void Line(string label, FormattableString fields)
    {
        if (!Active) return;
        try
        {
            writer.WriteLine(FormattableString.Invariant(
                $"{++sequence}\t{Time.frameCount}\t{Time.deltaTime:G9}\t{label}\t{FormattableString.Invariant(fields)}"));
        }
        catch (Exception e) { Fail(e); }
    }

    internal static void PositionWrite(string label, Vector3 position)
    {
        if (!Active) return;
        Stack(label + ".Stack");
        Line(label, $"position={position:G9}");
    }

    internal static void Stack(string label)
    {
        if (!Active) return;
        string stack = new System.Diagnostics.StackTrace(1, true).ToString();
        if (!stacks.TryGetValue(stack, out int id))
        {
            id = stacks.Count + 1;
            stacks.Add(stack, id);
            Line("Stack.Definition", $"id={id} text={stack.Replace("\r", "").Replace("\n", " | ").Replace("\t", " ")}");
        }
        Line(label, $"stack={id}");
    }

    internal static void State(string label, RopeController r)
    {
        if (!Active) return;
        var state = r.stateMachine.currentState;
        var steering = state as RopeSteeringState;
        var p = r.player;
        Line(label, $"player={p.GetInstanceID()} type={r.currentRope?.ropeType} state={state?.GetType().Name} instance={(state == null ? 0 : System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(state))} isSwinging={r.isSwinging} horizontal={steering?.IsHorizontalSteering} position={p.transform.position:G9} velocity={r.swingVelocity:G9} anchor={r.grapplePoint:G9} length={r.ropeLength:G9}");
    }

    internal static void InputFrame(RopeController r)
    {
        if (!Active) return;
        State("Rope.Update", r);
        var p = r.player;
        var cam = p.runCamera ? p.MainCamera : null;
        float x = Input.GetAxisRaw("Mouse X");
        float h = Input.GetAxisRaw("Horizontal");
        Line("Input.Sample", $"Rdown={Input.GetKeyDown(KeyCode.R)} Rheld={Input.GetKey(KeyCode.R)} Rup={Input.GetKeyUp(KeyCode.R)} mouseX={x:G9} mouseY={Input.GetAxisRaw("Mouse Y"):G9} horizontal={h:G9} moveX={p.inputData.moveInput.x:G9} aDown={Input.GetKeyDown(KeyCode.A)} dDown={Input.GetKeyDown(KeyCode.D)} aHeld={Input.GetKey(KeyCode.A)} dHeld={Input.GetKey(KeyCode.D)} cameraForward={cam?.transform.forward:G9} bodyForward={p.transform.forward:G9} focused={Application.isFocused}");
    }

    internal static void Config(RopeController r, PlayerMotor motor)
    {
        if (!Active) return;
        var p = r.player;
        var cc = p.controller;
        var dynamicGravity = p.GetComponent<DynamicGravity>();
        Line("Config.Rope", $"name={r.currentRope.name} point={r.currentPoint?.name} data={JsonUtility.ToJson(r.currentRope)}");
        Line("Config.Player", $"move={JsonUtility.ToJson(p.moveConfig)} momentumDecay={motor.momentumDecay:G9} momentumStop={motor.momentumStop:G9} radius={cc.radius:G9} height={cc.height:G9} center={cc.center:G9} skinWidth={cc.skinWidth:G9} minMoveDistance={cc.minMoveDistance:G9} stepOffset={cc.stepOffset:G9} slopeLimit={cc.slopeLimit:G9}");
        if (dynamicGravity)
            Line("Config.DynamicGravity", $"enabled={dynamicGravity.isActiveAndEnabled} data={JsonUtility.ToJson(dynamicGravity)}");
        Slots("Entry.Slots", p);
    }

    internal static void Slots(string label, PlayerController p)
    {
        if (!Active) return;
        var m = p.motionData;
        var rope = p.ropeController;
        Line(label, $"player={p.GetInstanceID()} position={p.transform.position:G9} ropeVelocity={rope?.swingVelocity:G9} ropeLength={rope?.ropeLength:G9} overrideMovement={p.state.ropeOverrideMovement} useGravity={m.useGravity} moveVelocity={m.moveVelocity:G9} gravityVelocity={m.gravityVelocity:G9} momentumVelocity={m.momentumVelocity:G9} externalVelocity={m.externalVelocity:G9} finalVelocity={m.finalVelocity:G9} currentVelocity={m.currentVelocity:G9}");
    }

    internal static void Swing(RopeController r, RopeData config, Vector3 radial, Vector3 gravityDelta)
    {
        if (!Active) return;
        Vector3 pos = r.player.transform.position;
        Line("Swing.BeforeGravity", $"position={pos:G9} anchor={r.grapplePoint:G9} configuredLength={config.ropeLength:G9} runtimeLength={r.ropeLength:G9} distance={Vector3.Distance(pos, r.grapplePoint):G9} radial={radial:G9} gravityDelta={gravityDelta:G9} velocity={r.swingVelocity:G9}");
    }

    internal static void Node(string label, RopeController r, CollisionFlags flags = CollisionFlags.None)
    {
        if (!Active) return;
        Line(label, $"position={r.player.transform.position:G9} velocity={r.swingVelocity:G9} flags={flags}");
    }

    internal static void Target(Transform camera, float moveX, float control, float maxAngle)
    {
        if (!Active) return;
        // 仅按 RopeSteering.Turn 的相同输入重建目标，实际转角读取其 out 值。
        Vector3 view = camera.forward;
        Vector3 right = camera.right;
        view.y = right.y = 0f;
        Vector3 target = view.normalized + right.normalized * (moveX * control);
        bool valid = view.sqrMagnitude >= 0.000001f && target.sqrMagnitude >= 0.000001f;
        Line("Turn.Target", $"cameraForward={camera.forward:G9} right={camera.right:G9} moveX={moveX:G9} control={control:G9} maxStep={maxAngle:G9} valid={valid} targetDirection={target.normalized:G9}");
    }
}
