using System.IO;
using Game.Puzzle;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Game.Editor
{
    public static class SetupPushPullTestRoom
    {
        const string ScenePath = "Assets/Scenes/PushPullTestRoom.unity";
        const string MaterialFolder = "Assets/Art/Materials";
        const string DataFolder = "Assets/Data";

        [MenuItem("Game/Dev/Setup Push Test Room")]
        static void Setup()
        {
            Scene scene = SceneManager.GetSceneByPath(ScenePath);
            if (!scene.IsValid() || !scene.isLoaded) scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
            SceneManager.SetActiveScene(scene);

            Shader lit = Shader.Find("Universal Render Pipeline/Lit");
            if (lit == null)
            {
                Debug.LogError("Could not find Shader 'Universal Render Pipeline/Lit'. Push test room setup was not saved.");
                return;
            }

            EnsureFolder("Assets/Art");
            EnsureFolder(MaterialFolder);
            Material light = CreateLitMaterial("PushableLight.mat", lit, new Color(0.78f, 0.57f, 0.32f));
            Material heavy = CreateLitMaterial("PushableHeavy.mat", lit, new Color(0.23f, 0.20f, 0.18f));
            Material feedback = CreateLitMaterial("PushableFeedback.mat", lit, new Color(1f, 0.68f, 0.16f));
            feedback.EnableKeyword("_EMISSION");
            feedback.SetColor("_EmissionColor", new Color(1f, 0.3f, 0.025f) * 1.5f);
            EditorUtility.SetDirty(feedback);

            PushableConfig railConfig = EnsureRailConfig();
            SetupBlock(scene, "Light Kinematic", light, LoadConfig("PushableLightKinematic", PushableMode.Kinematic), feedback, Vector3.one);
            SetupBlock(scene, "Light Physics", light, LoadConfig("PushableLightPhysics", PushableMode.PhysicsDriven), feedback, Vector3.one);
            SetupBlock(scene, "Heavy Kinematic", heavy, LoadConfig("PushableHeavyKinematic", PushableMode.Kinematic), feedback, new Vector3(1.5f, 1f, 1.5f));
            SetupBlock(scene, "Heavy Physics", heavy, LoadConfig("PushableHeavyPhysics", PushableMode.PhysicsDriven), feedback, new Vector3(1.5f, 1f, 1.5f));

            GameObject rail = FindOrCreatePrimitive(scene, "Rail Block", PrimitiveType.Cube);
            rail.transform.SetPositionAndRotation(new Vector3(14f, 0.55f, -3.5f), Quaternion.identity);
            rail.transform.localScale = Vector3.one;
            rail.layer = LayerMask.NameToLayer("Pushable");
            SetupBlockComponents(rail, railConfig, feedback, light);
            AddWorldLabel(rail, "Rail Block (X Rail)", 1.2f);

            GameObject plate = FindOrCreatePrimitive(scene, "Pressure Plate", PrimitiveType.Cube);
            plate.transform.SetPositionAndRotation(new Vector3(14f, 0.12f, -6f), Quaternion.identity);
            plate.transform.localScale = new Vector3(1.5f, 0.24f, 1.5f);
            plate.layer = 0;
            plate.GetComponent<BoxCollider>().isTrigger = true;
            plate.GetComponent<MeshRenderer>().sharedMaterial = heavy;
            AddWorldLabel(plate, "Pressure Plate (visual test)", 0.5f);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log("PushPullTestRoom setup complete: URP Lit materials, pushable feedback, labels, rail block and pressure plate created; scene saved.", scene.GetRootGameObjects()[0]);
        }

        static void SetupBlock(Scene scene, string name, Material material, PushableConfig config, Material feedback, Vector3 scale)
        {
            GameObject block = FindInScene(scene, name);
            if (block == null)
            {
                Debug.LogError($"Required block '{name}' was not found in {ScenePath}.");
                return;
            }
            block.transform.localScale = scale;
            block.layer = LayerMask.NameToLayer("Pushable");
            GameObjectUtility.RemoveMonoBehavioursWithMissingScript(block);
            block.GetComponent<MeshRenderer>().sharedMaterial = material;
            SetupBlockComponents(block, config, feedback, material);
            AddWorldLabel(block, name, scale.y + 0.45f);
        }

        static void SetupBlockComponents(GameObject block, PushableConfig config, Material feedback, Material bodyMaterial)
        {
            if (block.GetComponent<Rigidbody>() == null) block.AddComponent<Rigidbody>();
            if (block.GetComponent<BoxCollider>() == null) block.AddComponent<BoxCollider>();
            Pushable pushable = block.GetComponent<Pushable>();
            if (pushable == null) pushable = block.AddComponent<Pushable>();
            var serialized = new SerializedObject(pushable);
            serialized.FindProperty("config").objectReferenceValue = config;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            config.gripDistance = 0.2f;
            config.showGripFeedback = true;
            config.feedbackMaterial = feedback;
            config.axisMode = config.mode == PushableMode.Kinematic ? PushableAxisMode.AxisLocked : PushableAxisMode.Free;
            EditorUtility.SetDirty(config);
            block.GetComponent<MeshRenderer>().sharedMaterial = bodyMaterial;
            EditorUtility.SetDirty(pushable);
            EditorUtility.SetDirty(block);
        }

        static PushableConfig EnsureRailConfig()
        {
            const string path = DataFolder + "/PushableRail.asset";
            PushableConfig config = AssetDatabase.LoadAssetAtPath<PushableConfig>(path);
            if (config == null)
            {
                config = ScriptableObject.CreateInstance<PushableConfig>();
                config.mode = PushableMode.Kinematic;
                config.mass = 0.8f;
                AssetDatabase.CreateAsset(config, path);
            }
            config.axisMode = PushableAxisMode.AxisLocked;
            config.allowWorldX = true;
            config.allowWorldZ = false;
            config.gripDistance = 0.2f;
            config.showGripFeedback = true;
            config.feedbackMaterial = AssetDatabase.LoadAssetAtPath<Material>(MaterialFolder + "/PushableFeedback.mat");
            EditorUtility.SetDirty(config);
            return config;
        }

        static PushableConfig LoadConfig(string assetName, PushableMode mode)
        {
            PushableConfig config = AssetDatabase.LoadAssetAtPath<PushableConfig>($"{DataFolder}/{assetName}.asset");
            if (config == null)
            {
                Debug.LogError($"Missing PushableConfig asset {DataFolder}/{assetName}.asset");
                return null;
            }
            config.mode = mode;
            config.axisMode = mode == PushableMode.Kinematic ? PushableAxisMode.AxisLocked : PushableAxisMode.Free;
            config.gripDistance = 0.2f;
            config.maxLag = 0.15f;
            config.showGripFeedback = true;
            EditorUtility.SetDirty(config);
            return config;
        }

        static Material CreateLitMaterial(string fileName, Shader shader, Color color)
        {
            string path = MaterialFolder + "/" + fileName;
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }
            material.shader = shader;
            material.SetColor("_BaseColor", color);
            EditorUtility.SetDirty(material);
            return material;
        }

        static GameObject FindOrCreatePrimitive(Scene scene, string name, PrimitiveType type)
        {
            GameObject existing = FindInScene(scene, name);
            if (existing != null) return existing;
            GameObject created = GameObject.CreatePrimitive(type);
            created.name = name;
            SceneManager.MoveGameObjectToScene(created, scene);
            return created;
        }

        static void AddWorldLabel(GameObject target, string text, float height)
        {
            Transform existing = target.transform.Find("World Label");
            GameObject labelObject = existing != null ? existing.gameObject : new GameObject("World Label");
            labelObject.transform.SetParent(target.transform, false);
            labelObject.transform.localPosition = new Vector3(0f, height, 0f);
            labelObject.transform.localScale = Vector3.one * 0.35f;
            TextMeshPro label = labelObject.GetComponent<TextMeshPro>();
            if (label == null) label = labelObject.AddComponent<TextMeshPro>();
            label.text = text;
            label.fontSize = 2.4f;
            label.alignment = TextAlignmentOptions.Center;
            label.color = Color.white;
            label.enableWordWrapping = false;
            label.rectTransform.sizeDelta = new Vector2(8f, 1.2f);
            Camera camera = SceneView.lastActiveSceneView != null ? SceneView.lastActiveSceneView.camera : Camera.main;
            if (camera != null) labelObject.transform.rotation = Quaternion.LookRotation(camera.transform.position - labelObject.transform.position);
            EditorUtility.SetDirty(label);
        }

        static GameObject FindInScene(Scene scene, string name)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
                foreach (Transform item in root.GetComponentsInChildren<Transform>(true))
                    if (item.name == name) return item.gameObject;
            return null;
        }

        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path)?.Replace('\\', '/');
            string folder = Path.GetFileName(path);
            if (!string.IsNullOrEmpty(parent) && !AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, folder);
        }
    }
}
