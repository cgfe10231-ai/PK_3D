// 功能：在当前游戏场景中创建一组可整体撤销的训练场物体。
// 使用位置：Tools / PK_3D / Create Training Ground Prototype，无需挂载。
// 负责：本轮训练场的几何、碰撞、颜色、方向和距离标记。
// 不负责：场景切换或保存、修改既有物体、玩家、镜头或游戏逻辑。

using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class TrainingGroundPrototype
{
    const string RootName = "TrainingGround_Prototype";

    [MenuItem("Tools/PK_3D/Create Training Ground Prototype")]
    public static void Create()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (EditorApplication.isPlayingOrWillChangePlaymode ||
            scene.path != "Assets/Scenes/SampleScene.unity" ||
            UnityEditor.SceneManagement.PrefabStageUtility.GetCurrentPrefabStage() != null)
        {
            Debug.LogWarning("<color=#FFBE52>[TrainingGround] 请在 SampleScene 的编辑模式下执行。</color>");
            return;
        }

        foreach (GameObject item in scene.GetRootGameObjects())
        {
            if (item.name != RootName) continue;
            Debug.LogWarning("<color=#FFBE52>[TrainingGround] 已有同名根节点，未重复创建。</color>");
            return;
        }

        Shader shader = Shader.Find("Standard");
        if (!shader)
        {
            Debug.LogError("<color=#FF5555>[TrainingGround] 找不到 Standard Shader。</color>");
            return;
        }

        Undo.IncrementCurrentGroup();
        int group = Undo.GetCurrentGroup();
        const string action = "Create Training Ground Prototype";
        Undo.SetCurrentGroupName(action);

        var root = new GameObject(RootName);
        root.transform.position = new Vector3(-50f, 58.43f, -44f);

        Material Paint(string label, byte r, byte g, byte b)
        {
            var material = new Material(shader)
            {
                name = "Training " + label,
                color = new Color32(r, g, b, 255)
            };
            material.SetFloat("_Glossiness", 0.18f);
            Undo.RegisterCreatedObjectUndo(material, action);
            return material;
        }

        GameObject Block(string label, Vector3 center, Vector3 size, Material material, float pitch = 0f)
        {
            GameObject block = GameObject.CreatePrimitive(PrimitiveType.Cube);
            block.name = label;
            block.transform.SetParent(root.transform, false);
            block.transform.localPosition = center;
            block.transform.localRotation = Quaternion.Euler(pitch, 0f, 0f);
            block.transform.localScale = size;
            block.GetComponent<Renderer>().sharedMaterial = material;
            return block;
        }

        Material slate = Paint("Slate", 62, 78, 99);
        Material teal = Paint("Teal", 28, 183, 166);
        Material blue = Paint("Blue", 56, 121, 232);
        Material amber = Paint("Amber", 255, 177, 43);
        Material coral = Paint("Coral", 233, 83, 65);
        Material lime = Paint("Lime", 176, 223, 66);
        Material violet = Paint("Violet", 167, 107, 236);

        Block("Ground", new Vector3(0, -0.25f, 0), new Vector3(28, 0.5f, 22), slate);
        Block("Platform Low", new Vector3(-5, 0.75f, 1.5f), new Vector3(5, 1.5f, 5), teal);
        Block("Platform High", new Vector3(2, 1.5f, 1.5f), new Vector3(5, 3, 5), blue);
        Block("Wall", new Vector3(0, 2.5f, 7), new Vector3(17, 5, 0.6f), coral);

        // 上表面从地面 z=-7 延伸到低平台前沿 z=-1。
        Vector3 foot = new Vector3(-5, 0, -7);
        Vector3 lip = new Vector3(-5, 1.5f, -1);
        float pitch = -Mathf.Atan2(lip.y, lip.z - foot.z) * Mathf.Rad2Deg;
        Vector3 normal = Quaternion.Euler(pitch, 0, 0) * Vector3.up;
        Block("Ramp", (foot + lip) * 0.5f - normal * 0.1f,
            new Vector3(3.5f, 0.2f, Vector3.Distance(foot, lip)), amber, pitch);

        Block("Marker West", new Vector3(-11, 1, -6), new Vector3(1, 2, 1), lime);
        Block("Marker East", new Vector3(10, 2, 4), new Vector3(1, 4, 1), violet);
        Block("Marker South", new Vector3(6, 0.75f, -7), new Vector3(1.5f, 1.5f, 1.5f), coral);
        Block("Marker North", new Vector3(-11, 1.5f, 6), new Vector3(1, 3, 1), amber);

        // 沿 +Z 布置 20 米标尺。表面标记仅供观察，不改变可行走表面。
        void Stripe(string label, float x, float z, float width, float length,
            Material color, float yaw = 0f)
        {
            var stripe = Block(label, new Vector3(x, 0.004f, z),
                new Vector3(width, 0.008f, length), color);
            stripe.GetComponent<BoxCollider>().enabled = false;
            stripe.transform.localRotation = Quaternion.Euler(0, yaw, 0);
            stripe.GetComponent<Renderer>().shadowCastingMode =
                UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        Stripe("Distance rail", 8, 0, 0.07f, 20, teal);
        for (int m = 0; m <= 20; m++)
        {
            bool major = m % 5 == 0;
            float width = major ? 1.5f : 0.55f;
            Stripe("Distance " + m + " m", 8 + width / 2, -10 + m,
                width, major ? 0.16f : 0.07f, major ? amber : teal);
        }
        Stripe("Forward +Z", 0, -7.5f, 0.22f, 4, lime);
        Stripe("Forward left", -0.5f, -6, 0.22f, 1.5f, lime, 45);
        Stripe("Forward right", 0.5f, -6, 0.22f, 1.5f, lime, -45);
        Stripe("Right +X", 2.5f, -9.5f, 5, 0.18f, coral);
        Stripe("Right upper", 4.5f, -9, 0.18f, 1.5f, coral, -45);
        Stripe("Right lower", 4.5f, -10, 0.18f, 1.5f, coral, 45);

        Undo.RegisterCreatedObjectUndo(root, action);
        Undo.CollapseUndoOperations(group);
        Selection.activeGameObject = root;
        int solid = 0;
        foreach (BoxCollider box in root.GetComponentsInChildren<BoxCollider>())
            if (box.enabled) solid++;
        Debug.Log($"<color=#42E2AA>[TrainingGround] Created {root.name} scene={root.scene.path} children={root.transform.childCount} solid={solid} position={root.transform.position} dirty={scene.isDirty}</color>", root);
    }
}

/* 旧版独立场景流程已停用，保留待项目负责人确认。
// 功能：用 Unity 原生 API 创建并重开独立的训练场验证场景。
// 使用位置：编辑器 Tools / PK_3D 菜单，无需挂载。
// 负责：本次原型的几何体、碰撞体、专用材质、照明和场景保存验证。
// 不负责：修改原场景或已有资产、运行游戏、配置玩家和镜头。

using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class TrainingGroundPrototype
{
    const string ScenePath = "Assets/Scenes/TrainingGround_Prototype.unity";
    const string Folder = "Assets/Materials/TrainingGround_Prototype";

    [MenuItem("Tools/PK_3D/Create Training Ground Prototype")]
    public static void Create()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode ||
            File.Exists(ScenePath) || File.Exists(ScenePath + ".meta") ||
            Directory.Exists(Folder) || File.Exists(Folder + ".meta"))
        {
            Debug.LogWarning("<color=#FFB549>[TrainingGround] 请在编辑模式下使用，已有场景或材质目录不会被覆盖。</color>");
            return;
        }

        Shader shader = Shader.Find("Standard");
        if (!shader)
        {
            Debug.LogError("<color=#FF5555>[TrainingGround] 找不到 Standard Shader。</color>");
            return;
        }

        Scene original = SceneManager.GetActiveScene();
        Scene prototype = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
        try
        {
            if (!SceneManager.SetActiveScene(prototype))
                throw new System.InvalidOperationException("Cannot activate prototype scene.");

            AssetDatabase.CreateFolder("Assets/Materials", "TrainingGround_Prototype");
            Material Paint(string label, byte r, byte g, byte b)
            {
                var material = new Material(shader) { color = new Color32(r, g, b, 255) };
                material.SetFloat("_Glossiness", 0.18f);
                AssetDatabase.CreateAsset(material, Folder + "/" + label + ".mat");
                return material;
            }

            void Block(string label, Vector3 center, Vector3 size, Material material, float pitch = 0f)
            {
                // Cube 自带 BoxCollider，缩放与旋转同时作用于可见表面和碰撞体。
                GameObject block = GameObject.CreatePrimitive(PrimitiveType.Cube);
                block.name = label;
                block.transform.SetPositionAndRotation(center, Quaternion.Euler(pitch, 0f, 0f));
                block.transform.localScale = size;
                block.GetComponent<Renderer>().sharedMaterial = material;
            }

            Material slate = Paint("Slate", 62, 78, 99);
            Material teal = Paint("Teal", 28, 183, 166);
            Material blue = Paint("Blue", 56, 121, 232);
            Material amber = Paint("Amber", 255, 177, 43);
            Material coral = Paint("Coral", 233, 83, 65);
            Material lime = Paint("Lime", 176, 223, 66);
            Material violet = Paint("Violet", 167, 107, 236);

            Block("Ground", new Vector3(0, -0.25f, 0), new Vector3(28, 0.5f, 22), slate);
            Block("Platform Low", new Vector3(-5, 0.75f, 1.5f), new Vector3(5, 1.5f, 5), teal);
            Block("Platform High", new Vector3(2, 1.5f, 1.5f), new Vector3(5, 3, 5), blue);
            Block("Wall", new Vector3(0, 2.5f, 7), new Vector3(17, 5, 0.6f), coral);

            // 上表面从地面 z=-7 延伸到低平台前沿 z=-1。
            Vector3 foot = new Vector3(-5, 0, -7);
            Vector3 lip = new Vector3(-5, 1.5f, -1);
            float pitch = -Mathf.Atan2(lip.y, lip.z - foot.z) * Mathf.Rad2Deg;
            Vector3 normal = Quaternion.Euler(pitch, 0, 0) * Vector3.up;
            Block("Ramp", (foot + lip) * 0.5f - normal * 0.1f,
                new Vector3(3.5f, 0.2f, Vector3.Distance(foot, lip)), amber, pitch);

            Block("Marker West", new Vector3(-11, 1, -6), new Vector3(1, 2, 1), lime);
            Block("Marker East", new Vector3(10, 2, 4), new Vector3(1, 4, 1), violet);
            Block("Marker South", new Vector3(6, 0.75f, -7), new Vector3(1.5f, 1.5f, 1.5f), coral);
            Block("Marker North", new Vector3(-11, 1.5f, 6), new Vector3(1, 3, 1), amber);

            Light sun = new GameObject("Directional Light").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.transform.rotation = Quaternion.Euler(50, -32, 0);
            sun.shadows = LightShadows.Soft;
            sun.intensity = 1.15f;

            if (!EditorSceneManager.SaveScene(prototype, ScenePath))
                throw new IOException("Cannot save " + ScenePath);
            SceneManager.SetActiveScene(original);
            if (!EditorSceneManager.CloseScene(prototype, true))
                throw new System.InvalidOperationException("Cannot close saved prototype.");
            prototype = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
            int colliders = 0, lights = 0;
            foreach (GameObject root in prototype.GetRootGameObjects())
            {
                if (root.TryGetComponent(out BoxCollider box) && box.enabled &&
                    root.TryGetComponent(out Renderer renderer) && renderer.sharedMaterial)
                    colliders++;
                if (root.TryGetComponent(out Light light) && light.enabled)
                    lights++;
            }
            Debug.Log($"<color=#47DCA8>[TrainingGround] Reopened {prototype.path} loaded={prototype.isLoaded} roots={prototype.rootCount} collidersWithMaterial={colliders} lights={lights}</color>");
        }
        finally
        {
            SceneManager.SetActiveScene(original);
            if (prototype.IsValid() && prototype.isLoaded && prototype.path == ScenePath && !prototype.isDirty)
                EditorSceneManager.CloseScene(prototype, true);
        }
    }
}

*/
