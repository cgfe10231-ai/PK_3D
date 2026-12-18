// 功能：在当前 SampleScene 创建五段连续单绳摆荡训练场。
// 使用位置：Tools / PK_3D / Create Rope Training Ground Prototype，编辑模式，无需挂载。
// 负责：读取现场配置、预测参考路线、布置平台与可连接锚点、输出布局数据。
// 不负责：运行时控制、替玩家操作、修改已有对象或参数、保存或切换场景。
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class RopeTrainingGroundPrototype
{
    const string RootName = "RopeTrainingGround_Prototype";
    const string Action = "Create Rope Training Ground Prototype";
    const int Hz = 120;
    const float Dt = 1f / Hz;

    struct Sample
    {
        public Vector3 position, velocity;
    }

    sealed class Leg
    {
        public Sample entry, release, early, link, late;
        public Vector3 anchor, tangent, lowest;
        public float length;
    }

    // 只在执行菜单时使用。局部原点为起跳标记中心，+Z 为持续前进方向。
    sealed class Layout
    {
        readonly PlayerMoveConfig move;
        readonly PlayerMotor motor;
        readonly CharacterController capsule;
        readonly RopeData rope;
        public readonly float feet, clearance;
        public readonly List<Leg> legs = new List<Leg>();
        public Sample finish;
        public float catchY;

        public Layout(PlayerController player)
        {
            move = player.GetComponent<PlayerMoveConfig>();
            motor = player.GetComponent<PlayerMotor>();
            capsule = player.GetComponent<CharacterController>();
            rope = player.currentRope;
            feet = capsule.height * 0.5f - capsule.center.y;
            clearance = capsule.radius + capsule.skinWidth;
        }

        Vector3 Advance(Vector3 position, Vector3 delta)
        {
            return delta.magnitude >= capsule.minMoveDistance ? position + delta : position;
        }

        Sample Air(Vector3 start, Vector3 momentum, float seconds, bool jump = false)
        {
            Sample s = new Sample { position = start };
            float vertical = jump ? move.jumpForce : 0f;
            int frames = Mathf.RoundToInt(seconds * Hz);
            for (int i = 0; i < frames; i++)
            {
                // 起跳首帧地面检测仍有效；脱绳时重力速度已由摆荡清零。
                if (!jump || i > 0)
                    vertical += move.gravity * Dt;
                momentum = Vector3.MoveTowards(momentum, Vector3.zero, motor.momentumDecay * Dt);
                if (momentum.sqrMagnitude < motor.momentumStop * motor.momentumStop)
                    momentum = Vector3.zero;
                s.velocity = Vector3.forward * move.speed + Vector3.up * vertical + momentum;
                s.position = Advance(s.position, s.velocity * Dt);
            }
            return s;
        }

        Vector3 EntryTangent(Vector3 incoming, Vector3 radial)
        {
            Vector3 v = Vector3.ProjectOnPlane(incoming, radial);
            Vector3 forward = Vector3.ProjectOnPlane(Vector3.forward, radial);
            if (forward.sqrMagnitude > 0.0001f)
            {
                forward.Normalize();
                float speed = Vector3.Dot(v, forward);
                if (speed < rope.minimumForwardSpeed)
                    v += forward * (rope.minimumForwardSpeed - speed);
            }
            return v;
        }

        Leg Swing(Sample entry, Vector3 anchor)
        {
            Vector3 p = entry.position;
            float length = Mathf.Max(Vector3.Distance(p, anchor), capsule.radius + rope.minLengthPadding);
            Vector3 v = EntryTangent(entry.velocity, (p - anchor).normalized);
            var leg = new Leg { entry = entry, anchor = anchor, length = length, tangent = v, lowest = p };
            float duration = Mathf.Max(0.01f, rope.trainingPreviewDuration);
            float damping = Mathf.Pow(Mathf.Clamp01(rope.totalVelocityRetain), Dt / duration);
            for (float timer = 0f; timer < duration; timer += Dt)
            {
                v += Vector3.up * move.gravity * rope.gravityScale * Dt;
                v = Vector3.ProjectOnPlane(v, (p - anchor).normalized) * damping;
                p = Advance(p, v * Dt);
                Vector3 offset = p - anchor;
                if (offset.magnitude > 0.0001f)
                {
                    Vector3 correction = anchor + offset.normalized * length - p;
                    if (correction.sqrMagnitude > 0.000001f)
                        p = Advance(p, correction);
                    v = Vector3.ProjectOnPlane(v, (p - anchor).normalized);
                }
                if (p.y < leg.lowest.y) leg.lowest = p;
            }
            leg.release = new Sample { position = p, velocity = v };
            leg.early = Air(p, v, 0.15f);
            leg.link = Air(p, v, 0.25f);
            leg.late = Air(p, v, 0.35f);
            return leg;
        }

        // 比较不同悬挂高度和前伸量，优先保持衔接高度，兼顾早接、晚接的瞄准距离。
        Leg Choose(Sample entry, Leg previous, int index)
        {
            Leg best = null;
            float bestScore = float.PositiveInfinity;
            float height = capsule.height * 3f + clearance * (index % 3);
            float targetDrop = clearance * (0.5f + 0.25f * index);
            for (int i = 0; i <= 32; i++)
            {
                Vector3 anchor = entry.position + Vector3.up * height +
                    Vector3.forward * (height * (0.45f + 0.02f * i));
                Leg candidate = Swing(entry, anchor);
                float score = Mathf.Abs(candidate.link.position.y - entry.position.y + targetDrop);
                if (previous != null)
                {
                    float far = Mathf.Max(Vector3.Distance(previous.early.position, anchor),
                        Vector3.Distance(previous.late.position, anchor));
                    score += 0.02f * far;
                }
                if (score >= bestScore) continue;
                bestScore = score;
                best = candidate;
            }
            return best;
        }

        public void Predict()
        {
            Sample next = Air(Vector3.up * (feet + capsule.skinWidth), Vector3.zero, 0.30f, true);
            Leg previous = null;
            float bottom = 0f;
            for (int i = 0; i < 5; i++)
            {
                Leg leg = Choose(next, previous, i);
                legs.Add(leg);
                bottom = Mathf.Min(bottom, leg.lowest.y - feet, leg.late.position.y - feet);
                next = leg.link;
                previous = leg;
            }
            finish = Air(previous.release.position, previous.release.velocity, 0.55f);
            catchY = Mathf.Min(bottom, finish.position.y - feet) - 2f * capsule.height - clearance;
            Debug.Log($"<color=#63DFFF>[RopeGround] {AssetDatabase.GetAssetPath(rope)} " +
                $"speed={move.speed} jump={move.jumpForce} gravity={move.gravity} decay={motor.momentumDecay} stop={motor.momentumStop} " +
                $"height={capsule.height} radius={capsule.radius} skin={capsule.skinWidth} minMove={capsule.minMoveDistance} " +
                $"trainingPreviewDuration={rope.trainingPreviewDuration} retain={rope.totalVelocityRetain} minimum={rope.minimumForwardSpeed} " +
                $"scale={rope.gravityScale} padding={rope.minLengthPadding} Hz={Hz}</color>");
        }
    }

    static Vector3 FreeOrigin(Layout layout)
    {
        float end = layout.finish.position.z + 20f;
        var area = new Bounds(new Vector3(80f, 60f, (end - 24f) / 2f),
            new Vector3(30f, 42f + Mathf.Abs(layout.catchY), end + 24f));
        var occupied = new List<Bounds>();
        for (int i = 0; i < SceneManager.sceneCount; i++)
        foreach (var root in SceneManager.GetSceneAt(i).GetRootGameObjects())
        {
            foreach (var r in root.GetComponentsInChildren<Renderer>(true))
                occupied.Add(r.bounds);
            foreach (var c in root.GetComponentsInChildren<Collider>(true))
                occupied.Add(c.bounds);
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
                occupied.Add(new Bounds(t.position, Vector3.zero));
        }
        foreach (Bounds b in occupied)
        {
            if (!area.Intersects(b)) continue;
            Vector3 center = area.center;
            center.x = b.max.x + area.extents.x + 5f;
            area.center = center;
            // 重新从头检查新位置，向右移动直到整个区域空闲。
            while (occupied.Exists(other => area.Intersects(other)))
                area.center += Vector3.right * area.size.x;
            break;
        }
        return new Vector3(area.center.x, area.center.y, 0f);
    }

    static GameObject Child(string name, Transform parent, Vector3 pos)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        return go;
    }

    static void Block(Transform parent, string name, Vector3 pos, Vector3 size,
        Material material, int ground = -1, float yaw = 0f)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale = size;
        go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
        go.GetComponent<MeshRenderer>().sharedMaterial = material;
        if (ground >= 0) go.layer = ground;
        else Object.DestroyImmediate(go.GetComponent<BoxCollider>());
    }

    static void Platforms(Transform root, Layout plan, int ground)
    {
        var field = Child("Runway and recovery", root, Vector3.zero).transform;
        Material Paint(string label, Color32 color)
        {
            var mat = new Material(Shader.Find("Standard")) { name = "Rope course " + label, color = color };
            mat.SetFloat("_Glossiness", 0.15f);
            Undo.RegisterCreatedObjectUndo(mat, Action);
            return mat;
        }

        var deck = Paint("Slate", new Color32(40, 61, 85, 255));
        var mint = Paint("Mint", new Color32(41, 225, 189, 255));
        var gold = Paint("Gold", new Color32(255, 180, 44, 255));
        var net = Paint("Recovery", new Color32(102, 85, 140, 255));
        void Platform(string name, float from, float to, float y, float width, Material mat)
        {
            Block(field, name, new Vector3(0, y - 0.4f, (from + to) / 2f),
                new Vector3(width, 0.8f, to - from), mat, ground);
        }

        float landing = plan.finish.position.z;
        float top = plan.finish.position.y - plan.feet;
        float lip = plan.legs[4].early.position.z + plan.clearance;
        Platform("Start", -16f, 0.8f, 0f, 8f, deck);
        Platform("Finish", lip, landing + 12f, top, 10f, mint);
        Platform("Catch", -18f, landing + 15f, plan.catchY, 22f, net);
        Block(field, "Jump zone", Vector3.up * 0.006f, new Vector3(7.9f, 0.012f, 1.4f), gold);
        Block(field, "Start line", new Vector3(0, 0.006f, -12), new Vector3(7.9f, 0.012f, 0.16f), mint);
        for (int side = -1; side <= 1; side += 2)
        {
            for (int i = 0; i < 4; i++)
                Block(field, "Forward +Z", new Vector3(side * 0.43f, 0.01f, -10 + 2.5f * i),
                    new Vector3(0.17f, 0.02f, 1.35f), mint, -1, -side * 42f);
            Block(field, "Finish edge", new Vector3(side * 4.7f, top + 0.01f, landing + 4),
                new Vector3(0.2f, 0.02f, 14), deck);
        }
        for (int i = 0; i < 10; i++)
            Block(field, "Finish line", new Vector3(i - 4.5f, top + 0.012f, landing + 4 + i % 2),
                new Vector3(1, 0.024f, 1), deck);
    }

    static RopePoint Anchor(Transform root, int index, Vector3 position, int layer,
        Material idle, Material target)
    {
        Transform station = Child($"Anchor {index:00}", root, position).transform;
        var point = Child("RopePoint", station, Vector3.zero);
        point.layer = layer;
        SphereCollider trigger = point.AddComponent<SphereCollider>();
        trigger.radius = 0.5f;
        trigger.isTrigger = true;
        trigger.enabled = true;
        Transform center = Child("targetPoint", point.transform, Vector3.zero).transform;
        var sphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        sphere.transform.SetParent(center, false);
        Object.DestroyImmediate(sphere.GetComponent<SphereCollider>());
        var ropePoint = point.AddComponent<RopePoint>();
        ropePoint.meshRenderer = sphere.GetComponent<MeshRenderer>();
        ropePoint.meshRenderer.sharedMaterial = idle;
        ropePoint.idleMaterial = idle;
        ropePoint.targetMaterial = target;

        var number = Child("Number", station, new Vector3(1.25f, 0, 0)).AddComponent<TextMesh>();
        number.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        number.GetComponent<MeshRenderer>().sharedMaterial = number.font.material;
        number.text = index.ToString("00");
        number.anchor = TextAnchor.MiddleCenter;
        number.fontSize = 96;
        number.characterSize = 0.1f;
        number.color = new Color32(255, 190, 40, 255);
        return ropePoint;
    }

    static void Report(Layout plan, int i, RopePoint point)
    {
        Leg leg = plan.legs[i];
        Vector3 origin = point.transform.root.position;
        Vector3 delta = i == 0 ? Vector3.zero : leg.anchor - plan.legs[i - 1].anchor;
        string Link(Sample sample)
        {
            string distance = i + 1 < plan.legs.Count
                ? Vector3.Distance(sample.position, plan.legs[i + 1].anchor).ToString("F3") : "-";
            return $"{(origin + sample.position).ToString("F3")}/{sample.velocity.ToString("F3")}/{distance}";
        }
        var hit = point.GetComponent<SphereCollider>();
        Debug.Log($"<color=#60E2AB>[RopeGround] #{i + 1} world={point.transform.position.ToString("F3")} " +
            $"dz={delta.z:F3} dy={delta.y:F3} L={leg.length:F3} in={leg.entry.velocity.ToString("F3")} " +
            $"tangent={leg.tangent.ToString("F3")} out={leg.release.velocity.ToString("F3")} " +
            $"low={(origin + leg.lowest).ToString("F3")} release={(origin + leg.release.position).ToString("F3")} " +
            $"t15={Link(leg.early)} t25={Link(leg.link)} t35={Link(leg.late)} " +
            $"layer={point.gameObject.layer} trigger={hit.enabled && hit.isTrigger} radius={hit.radius} " +
            $"point={hit.GetComponent<RopePoint>() == point && point.enabled} " +
            $"visual={point.meshRenderer.enabled && point.meshRenderer.sharedMaterial == point.idleMaterial} " +
            $"materials={point.idleMaterial.name}/{point.targetMaterial.name}</color>", point);
    }

    [MenuItem("Tools/PK_3D/Create Rope Training Ground Prototype")]
    public static void Create()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (EditorApplication.isPlayingOrWillChangePlaymode || scene.path != "Assets/Scenes/SampleScene.unity" ||
            UnityEditor.SceneManagement.PrefabStageUtility.GetCurrentPrefabStage() != null)
        {
            Debug.LogWarning("<color=#FFBA44>[RopeGround] 请在 SampleScene 编辑模式下执行。</color>");
            return;
        }

        PlayerController player = null;
        foreach (GameObject item in scene.GetRootGameObjects())
        {
            if (item.name == RootName)
            {
                Debug.LogWarning("<color=#FFBA44>[RopeGround] 已存在同名训练场，未重复生成。</color>");
                return;
            }
            if (!player) player = item.GetComponentInChildren<PlayerController>();
        }

        int ground = LayerMask.NameToLayer("Ground");
        int layer = LayerMask.NameToLayer("RopePoint");
        Material idle = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Rope_Idle_Mat.mat");
        Material target = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Rope_Target_Mat.mat");
        if (!player || !player.currentRope || !player.GetComponent<PlayerMoveConfig>() ||
            !player.GetComponent<CharacterController>() || !player.GetComponent<PlayerMotor>() ||
            !player.GetComponent<PlayerEnvironmentSensor>() || !idle || !target || !Shader.Find("Standard") ||
            ground < 0 || layer < 0 || (player.ropeLayer.value & (1 << layer)) == 0 ||
            (player.GetComponent<PlayerEnvironmentSensor>().groundMask.value & (1 << ground)) == 0 ||
            !Physics.queriesHitTriggers)
        {
            Debug.LogError("<color=#FF5555>[RopeGround] 场景引用、材质、检测层或触发器查询不可用，未生成。</color>");
            return;
        }

        var plan = new Layout(player);
        plan.Predict();
        Vector3 origin = FreeOrigin(plan);
        Undo.IncrementCurrentGroup();
        int group = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName(Action);
        var root = new GameObject(RootName);
        root.transform.position = origin;
        Platforms(root.transform, plan, ground);
        for (int i = 0; i < plan.legs.Count; i++)
        {
            RopePoint point = Anchor(root.transform, i + 1, plan.legs[i].anchor, layer, idle, target);
            Report(plan, i, point);
        }

        Undo.RegisterCreatedObjectUndo(root, Action);
        Undo.CollapseUndoOperations(group);
        Selection.activeGameObject = root;
        Vector3 start = origin + new Vector3(0, plan.feet + player.GetComponent<CharacterController>().skinWidth, -12);
        Debug.Log($"<color=#60E2AB>[RopeGround] Created {root.name} scene={root.scene.path} " +
            $"start={start.ToString("F3")} jump={origin.ToString("F3")} direction=+Z " +
            $"finish={(origin + plan.finish.position - Vector3.up * plan.feet).ToString("F3")} " +
            $"catchY={origin.y + plan.catchY:F3} ground={ground} ropeMask={player.ropeLayer.value} dirty={scene.isDirty}</color>", root);
    }
}
