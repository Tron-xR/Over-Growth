using System.IO;
using Game.Parts;
using Game.Puzzle;
using Game.World;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using static Game.EditorTools.BuildLabCourtyard;

namespace Game.EditorTools
{
    /// Menu: Game > Setup > Build Lab Ward.
    /// Grey-box of floor B3 from docs/LEVEL_01_LAB.md, using LabCourtyard's player, camera and systems.
    /// Rebuilding discards manual scene edits. The scene is only written when the whole build succeeds.
    public static class BuildLabWard
    {
        const string SourceScene = "Assets/Scenes/LabCourtyard.unity";
        const string ScenePath = "Assets/Scenes/LabWard.unity";
        const string ArmPath = "Assets/Data/Parts/ward_arm.asset";
        const float Low = 0.7f, Inner = 1.8f, Tall = 4f;

        static Transform world;
        static Material wall, ground;

        [MenuItem("Game/Setup/Build Lab Ward")]
        static void BuildFromMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (File.Exists(ScenePath) && !EditorUtility.DisplayDialog("Rebuild Lab Ward",
                    "This replaces LabWard.unity. Manual edits to that scene will be lost.", "Rebuild", "Cancel")) return;
            Build();
        }

        public static void Build()
        {
            CreateMaterials();
            ground = Stylized("Ward Floor", new Color(0.4f, 0.46f, 0.47f), m => { m.SetFloat("_TileSize", 1.5f); m.SetFloat("_LowHeight", 0.01f); m.SetColor("_LowColor", Color.white); });
            wall = Stylized("Ward Wall", new Color(0.46f, 0.56f, 0.55f), _ => { });

            Scene scene = EditorSceneManager.OpenScene(SourceScene, OpenSceneMode.Single);
            Object.DestroyImmediate(Find("Courtyard"));
            Object.DestroyImmediate(Find("Carryable Canister"));
            world = new GameObject("Ward").transform;

            BuildRooms();
            BuildPuzzles();
            BuildProps();
            BuildStart();
            BuildLight();

            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, ScenePath)) throw new IOException($"Could not save {ScenePath}.");
            AssetDatabase.SaveAssets();
            Debug.Log("LabWard built.");
        }

        // Right to left along the south side: landing, Ward 1, Ward 2, workshop. Then back along the corridor to the lift.
        static void BuildRooms()
        {
            Part("Floor", cube, ground, world, new Vector3(0f, -0.5f, 7.5f), new Vector3(46f, 1f, 17f)).AddComponent<BoxCollider>();

            // Near sides are low and far sides tall, so the camera always sees in.
            WallX(0f, -22f, 22f, Low);
            WallZ(-22f, 0f, 15f, Low);
            WallX(15f, -22f, 22f, Tall);
            WallZ(22f, 0f, 15f, Tall);

            WallZ(14f, 0f, 3f, Inner); WallZ(14f, 6f, 9f, Inner);
            WallZ(2f, 0f, 3f, Inner); WallZ(2f, 6f, 9f, Inner);
            WallZ(-10f, 0f, 3f, Inner); WallZ(-10f, 6f, 9f, Inner);
            WallX(9f, -22f, -19f, Inner); WallX(9f, -16f, 22f, Inner);

            // Narrow neck that the heavy machine fills.
            foreach (float z in new[] { 9.9f, 14.1f })
                Solid("Neck", wall, new Vector3(-4f, Inner / 2f, z), new Vector3(1.2f, Inner, 1.4f));
            // Alcove for the second bed. It is open only to the south.
            WallZ(-5.5f, 6.6f, 8.8f, 1.2f);
            WallZ(-2.5f, 6.6f, 8.8f, 1.2f);
        }

        static void BuildPuzzles()
        {
            GameObject bed = Find("Power Crate");
            foreach (string child in new[] { "Band", "Band", "Core", "Core" }) Object.DestroyImmediate(bed.transform.Find(child).gameObject);
            GameObject machine = Object.Instantiate(bed);
            GameObject secondBed = Object.Instantiate(bed);

            SetBed(bed, "Bed 1", new Vector3(9f, 0.45f, 2.6f));
            SetBed(secondBed, "Bed 2", new Vector3(-4f, 0.45f, 7.7f));

            machine.name = "Conversion Machine";
            machine.transform.SetPositionAndRotation(new Vector3(-4f, 1f, 12f), Quaternion.identity);
            machine.transform.localScale = new Vector3(2.4f, 2f, 2.6f);
            machine.GetComponent<MeshRenderer>().sharedMaterial = rust;
            Wire(machine.GetComponent<Pushable>(), "config", AssetDatabase.LoadAssetAtPath<PushableConfig>("Assets/Data/PushableHeavyKinematic.asset"));
            Part("Boiler", cube, metal, machine.transform, new Vector3(0f, 0.62f, 0f), new Vector3(0.6f, 0.24f, 0.6f));

            GameObject door = Find("Courtyard Door");
            GameObject secondDoor = Object.Instantiate(door);
            SetDoor(door, "Ward 1 Door", 2f, "puzzle.ward_bed_1", "door.ward_1", new Vector3(4.6f, 0f, 6.4f));
            // The plate sits against the south wall, so pulling alone cannot reach it. The player must go round and push.
            SetDoor(secondDoor, "Ward 2 Door", -10f, "puzzle.ward_bed_2", "door.ward_2", new Vector3(-7f, 0f, 0.95f)).localScale = new Vector3(1f, 1f, 0.6f);

            PartData arm = AssetDatabase.LoadAssetAtPath<PartData>(ArmPath);
            if (arm == null)
            {
                arm = ScriptableObject.CreateInstance<PartData>();
                arm.id = "ward_arm"; arm.displayName = "Ward Arm"; arm.category = PartCategory.Arm; arm.slotCost = 2;
                arm.pushPullForce = 1.3f; arm.powerDrainMultiplier = 1.4f;
                arm.description = "Lifting arm from a hospital bed. Moves heavy machines, but drains more power.";
                AssetDatabase.CreateAsset(arm, ArmPath);
            }
            GameObject pickup = Find("Wheel Base Pickup");
            pickup.name = "Ward Arm Pickup";
            pickup.transform.SetPositionAndRotation(new Vector3(-16f, 0.7f, 3f), Quaternion.Euler(0f, 30f, 90f));
            Wire(pickup.GetComponent<PartPickup>(), "part", arm);
            var save = new SerializedObject(Find("Save Coordinator").GetComponent<Game.Core.SaveCoordinator>());
            SerializedProperty catalog = save.FindProperty("partCatalog");
            catalog.arraySize++;
            catalog.GetArrayElementAtIndex(catalog.arraySize - 1).objectReferenceValue = arm;
            save.ApplyModifiedPropertiesWithoutUndo();

            Part("Lift Pad", cube, metal, world, new Vector3(18f, 0.03f, 12f), new Vector3(4f, 0.06f, 4f));
            GameObject lever = Part("Lift Power", cube, glow, world, new Vector3(18f, 0.9f, 12f), Vector3.one * 0.6f, Quaternion.Euler(45f, 45f, 0f), false);
            lever.AddComponent<SphereCollider>().isTrigger = true;
            Wire(lever.AddComponent<FlagPickup>(), "flag", "door.lab_lift_b4");
        }

        static void BuildProps()
        {
            foreach (float x in new[] { 7.6f, 9.9f, 12.2f })
            {
                Solid("Old Bed", tank, new Vector3(x, 0.35f, 7.7f), new Vector3(1.2f, 0.7f, 2f));
                Part("Old Headboard", cube, metal, world, new Vector3(x, 0.7f, 8.7f), new Vector3(1.2f, 1.4f, 0.12f));
            }
            Solid("Workbench", metal, new Vector3(-20.5f, 0.5f, 4f), new Vector3(1.4f, 1f, 5f));
            Solid("Stairs From B4", stair, new Vector3(20.6f, 0.15f, 4.5f), new Vector3(2.4f, 0.3f, 3f));

            Label("START", new Vector3(17.6f, 0f, 2f), 5f);
            Label("1  Push the bed\nonto the plate", new Vector3(8.6f, 0f, 5f), 4f);
            Label("2  Pull the bed out,\ngo round, push it", new Vector3(-1.2f, 0f, 2.6f), 4f);
            Label("3  Take the arm\nTab: equip it", new Vector3(-13.2f, 0f, 5.6f), 4f);
            Label("4  Heavy machine:\npush it with the arm", new Vector3(-9.5f, 0f, 12f), 4f);
            Label("5  LIFT", new Vector3(13f, 0f, 12f), 5f);
        }

        static void BuildStart()
        {
            var at = new Vector3(17.5f, 1f, 4.5f);
            Quaternion facing = Quaternion.Euler(0f, 270f, 0f);
            Find("Player").transform.SetPositionAndRotation(at, facing);
            GameObject respawn = Find("Room Respawn Point");
            respawn.transform.SetPositionAndRotation(at, facing);
            Wire(respawn.GetComponent<RespawnPoint>(), "areaId", "ward");
            Wire(Find("Respawn Manager").GetComponent<RespawnManager>(), "currentAreaId", "ward");
            Find("Main Camera").GetComponent<Game.CameraRig.FixedFollowCamera>().SnapToTarget();
        }

        static void BuildLight()
        {
            Light sun = Find("Directional Light").GetComponent<Light>();
            sun.transform.rotation = Quaternion.Euler(58f, 152f, 0f);
            sun.color = new Color(0.72f, 0.86f, 1f);
            sun.intensity = 0.75f;
            RenderSettings.ambientSkyColor = new Color(0.3f, 0.37f, 0.46f);
            RenderSettings.ambientEquatorColor = new Color(0.24f, 0.29f, 0.37f);
            RenderSettings.ambientGroundColor = new Color(0.17f, 0.19f, 0.24f);
            RenderSettings.fogColor = new Color(0.07f, 0.09f, 0.12f);
            Find("Main Camera").GetComponent<Camera>().backgroundColor = RenderSettings.fogColor;
            // Teal shows the way: both plates, the arm and the lift.
            foreach (Vector3 at in new[] { new Vector3(4.6f, 1.6f, 6.4f), new Vector3(-7f, 1.6f, 1.6f), new Vector3(-16f, 1.8f, 3f), new Vector3(18f, 2f, 12f) })
                PointLight(world, at, 5f, 4f);
            PointLight(world, new Vector3(-4f, 3.2f, 12f), 6f, 6f).color = new Color(1f, 0.6f, 0.3f);
        }

        static void SetBed(GameObject bed, string name, Vector3 at)
        {
            bed.name = name;
            bed.transform.SetPositionAndRotation(at, Quaternion.identity);
            bed.transform.localScale = new Vector3(2.2f, 0.9f, 1.2f);
            bed.GetComponent<MeshRenderer>().sharedMaterial = shell;
            Part("Headboard", cube, brass, bed.transform, new Vector3(-0.47f, 0.25f, 0f), new Vector3(0.06f, 1.5f, 1f));
            Part("Pillow", cube, metal, bed.transform, new Vector3(-0.3f, 0.55f, 0f), new Vector3(0.2f, 0.16f, 0.7f));
        }

        static Transform SetDoor(GameObject door, string name, float x, string plateFlag, string doorFlag, Vector3 plate)
        {
            door.name = name;
            door.transform.SetPositionAndRotation(new Vector3(x, 1.1f, 4.5f), Quaternion.Euler(0f, 90f, 0f));
            door.transform.Find("Closed Visual").localScale = new Vector3(3f, 2.2f, 0.3f);
            door.transform.Find("Blocker").GetComponent<BoxCollider>().size = new Vector3(3.1f, 2.2f, 0.5f);
            var gate = door.GetComponent<PuzzleGate>();
            SetGate(gate, plateFlag, doorFlag, "Locked. That floor plate must control it.", 2.4f);
            return Plate(world, plate, plateFlag, gate);
        }

        static void WallX(float z, float x0, float x1, float height) =>
            Solid("Wall", wall, new Vector3((x0 + x1) / 2f, height / 2f, z), new Vector3(x1 - x0 + 0.4f, height, 0.4f));

        static void WallZ(float x, float z0, float z1, float height) =>
            Solid("Wall", wall, new Vector3(x, height / 2f, (z0 + z1) / 2f), new Vector3(0.4f, height, z1 - z0));

        static void Solid(string name, Material material, Vector3 at, Vector3 size) =>
            Part(name, cube, material, world, at, size).AddComponent<BoxCollider>();

        static void Label(string text, Vector3 at, float size)
        {
            var label = new GameObject("Label").AddComponent<TextMeshPro>();
            label.transform.SetParent(world, false);
            label.transform.SetPositionAndRotation(at + Vector3.up * 0.03f, Quaternion.Euler(90f, 45f, 0f)); // Flat on the floor, facing the camera.
            label.text = text;
            label.fontSize = size;
            label.alignment = TextAlignmentOptions.Center;
            label.textWrappingMode = TextWrappingModes.NoWrap;
        }
    }
}
