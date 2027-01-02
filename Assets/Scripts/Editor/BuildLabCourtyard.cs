using System.IO;
using System.Reflection;
using Game.CameraRig;
using Game.Player;
using Game.Puzzle;
using Game.UI;
using Game.World;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace Game.EditorTools
{
    /// Menu: Game > Setup > Build Lab Courtyard.
    /// Rebuilds LabCourtyard.unity from SampleScene's wired systems plus generated low-poly scenery.
    /// Rebuilding discards manual scene edits; tuning assets and materials that already exist are kept.
    public static class BuildLabCourtyard
    {
        const string SourceScene = "Assets/Scenes/SampleScene.unity";
        const string ScenePath = "Assets/Scenes/LabCourtyard.unity";
        const string BuildPath = "Assets/Scenes/LabCourtyard.building.unity";
        const string MaterialFolder = "Assets/Art/Materials/Courtyard";
        const string DataFolder = "Assets/Data/Courtyard";
        const string MeshPath = "Assets/Art/Models/CourtyardMeshes.asset";
        const string PlateFlag = "puzzle.courtyard_plate";

        static LowPolyMeshes meshes;
        internal static Mesh cube;
        static System.Random random;
        internal static Material floor, stair, stairLight, stone, stoneDark, metal, brass, tank, rust, leaf, leafDark, bark, shell, brain, glow, glass, trail;

        [MenuItem("Game/Setup/Build Lab Courtyard")]
        static void BuildFromMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (File.Exists(ScenePath) && !EditorUtility.DisplayDialog("Rebuild Lab Courtyard",
                    "This replaces LabCourtyard.unity. Manual edits to that scene will be lost.", "Rebuild", "Cancel")) return;
            Build();
        }

        public static void Build()
        {
            foreach (string folder in new[] { MaterialFolder, DataFolder, "Assets/Art/Models" }) Directory.CreateDirectory(folder);
            AssetDatabase.Refresh();
            random = new System.Random(7);
            meshes = new LowPolyMeshes(MeshPath);
            CreateMaterials();

            // Build in a temporary scene so a failed build leaves the working level untouched.
            string sceneToOpen = SourceScene;
            try
            {
                File.Copy(SourceScene, BuildPath, true);
                AssetDatabase.ImportAsset(BuildPath, ImportAssetOptions.ForceUpdate);
                Scene scene = EditorSceneManager.OpenScene(BuildPath, OpenSceneMode.Single);
                BuildScene();
                EditorSceneManager.MarkSceneDirty(scene);
                if (!EditorSceneManager.SaveScene(scene)) throw new IOException($"Could not save {BuildPath}.");
                AssetDatabase.SaveAssets();
                // Overwrite the file, not the asset, so the scene keeps its GUID.
                File.Copy(BuildPath, ScenePath, true);
                AssetDatabase.ImportAsset(ScenePath, ImportAssetOptions.ForceUpdate);
                sceneToOpen = ScenePath;
            }
            finally
            {
                EditorSceneManager.OpenScene(sceneToOpen, OpenSceneMode.Single);
                AssetDatabase.DeleteAsset(BuildPath);
            }
            Debug.Log("LabCourtyard built.");
        }

        static void BuildScene()
        {
            foreach (string name in new[] { "Access Card", "Mobility Device", "Greybox Floor", "Room Wall Back", "Room Wall Left",
                "Room Wall Right", "Exit Wall Left", "Exit Wall Right", "Carryable Ball" })
                Object.DestroyImmediate(Find(name));

            var world = new GameObject("Courtyard").transform;
            BuildGround(world);
            BuildWalls(world);
            BuildLedge(world);
            BuildTower(world);
            BuildProps(world);
            // SampleScene's inventory points at a missing sub-asset ID, so it is wired again here.
            Wire(Find("HUD").GetComponent<InventoryUI>(), "controls", AssetDatabase.LoadAssetAtPath<InputActionAsset>("Assets/Data/Controls.inputactions"));
            BuildPlayer();
            BuildPuzzle(world);
            BuildLook();
        }

        // ---------- Scenery ----------

        static void BuildGround(Transform world)
        {
            GameObject ground = Part("Ground", cube, floor, world, new Vector3(0f, -0.5f, 0f), new Vector3(46f, 1f, 46f));
            ground.AddComponent<BoxCollider>();
            // Grass pushing up between slabs; moss itself is painted by the floor material.
            for (int i = 0; i < 16; i++)
            {
                Vector3 at = new Vector3(R(-19f, 19f), 0f, R(-19f, 19f));
                if (at.magnitude < 4f) continue;
                for (int j = 0; j < 6; j++) Grass(world, at + new Vector3(R(-1f, 1f), 0f, R(-1f, 1f)));
            }
        }

        static void BuildWalls(Transform world)
        {
            // Far sides: tall broken facades. The doorway sits at x = -4 on the +Z side.
            float[] heights = { 4.6f, 5.2f, 3.6f, 4.4f, 5f, 2.8f, 4.2f, 3.4f };
            for (int i = 0; i < 8; i++)
            {
                float x = -20f + i * 5f;
                if (i == 3) continue; // Doorway bay.
                WallSegment(world, new Vector3(x, 0f, 17f), new Vector3(5f, heights[i], 0.8f), false);
            }
            // Door bay is 5 wide: two jambs and a lintel around a 3 wide opening.
            WallSegment(world, new Vector3(-7f, 0f, 17f), new Vector3(1f, 4.4f, 1f), true);
            WallSegment(world, new Vector3(-3f, 0f, 17f), new Vector3(1f, 4.4f, 1f), true);
            GameObject lintel = Part("Lintel", cube, stoneDark, world, new Vector3(-5f, 3.9f, 17f), new Vector3(5.4f, 1f, 1.2f));
            lintel.AddComponent<BoxCollider>();
            for (int i = 0; i < 9; i++)
                WallSegment(world, new Vector3(21.5f, 0f, -20f + i * 4.2f), new Vector3(0.8f, 2.6f + (i * 37 % 10) * 0.28f, 4.2f), false);

            // Near sides stay low so they never hide the player.
            for (int i = 0; i < 9; i++)
            {
                WallSegment(world, new Vector3(-20f + i * 5f, 0f, -21f), new Vector3(4.6f, 0.5f + (i * 53 % 10) * 0.07f, 0.8f), false);
                WallSegment(world, new Vector3(-21.5f, 0f, -20f + i * 4.6f), new Vector3(0.8f, 0.5f + (i * 29 % 10) * 0.07f, 4.2f), false);
            }
            Boundary(world, new Vector3(0f, 3f, -21.2f), new Vector3(46f, 6f, 0.6f));
            Boundary(world, new Vector3(-21.7f, 3f, 0f), new Vector3(0.6f, 6f, 46f));
            Boundary(world, new Vector3(21.9f, 3f, 0f), new Vector3(0.4f, 6f, 46f));

            // Alcove behind the door.
            WallSegment(world, new Vector3(-8.4f, 0f, 19.8f), new Vector3(0.6f, 3f, 5f), false);
            WallSegment(world, new Vector3(-1.6f, 0f, 19.8f), new Vector3(0.6f, 3f, 5f), false);
            WallSegment(world, new Vector3(-5f, 0f, 22.4f), new Vector3(7.4f, 3.6f, 0.6f), false);
        }

        static void WallSegment(Transform world, Vector3 at, Vector3 size, bool dark)
        {
            GameObject wall = Part("Wall", cube, dark ? stoneDark : stone, world, at + Vector3.up * size.y / 2f, size);
            wall.AddComponent<BoxCollider>();
            // Children are parented through an unscaled holder; the wall itself is scaled.
            Transform dressing = new GameObject("Dressing").transform;
            dressing.SetParent(world, false);
            dressing.position = at;
            bool alongX = size.x > size.z;
            float length = Mathf.Max(size.x, size.z);
            for (int i = 0; i < Mathf.CeilToInt(length / 1.6f); i++)
            {
                float offset = R(-length / 2f, length / 2f);
                Vector3 along = alongX ? new Vector3(offset, 0f, 0f) : new Vector3(0f, 0f, offset);
                Vector3 front = alongX ? new Vector3(0f, 0f, -size.z / 2f) : new Vector3(-size.x / 2f, 0f, 0f);
                if (R(0f, 1f) < 0.6f) // Broken top course.
                    Part("Broken Top", cube, stoneDark, dressing, along + Vector3.up * (size.y + 0.1f),
                        alongX ? new Vector3(R(0.5f, 1.2f), R(0.2f, 0.5f), size.z * 0.96f) : new Vector3(size.x * 0.96f, R(0.2f, 0.5f), R(0.5f, 1.2f)));
                Grass(dressing, along + front * 1.5f);
                if (size.y > 2f && R(0f, 1f) < 0.55f) Vine(dressing, along + front, size.y, alongX);
                if (R(0f, 1f) < 0.5f)
                    Part("Rubble", meshes.Blob(random.Next(4) + 10, 0.25f), stoneDark, dressing, along + front * 2.2f + Vector3.up * 0.08f,
                        Vector3.one * R(0.12f, 0.32f), Quaternion.Euler(R(0f, 360f), R(0f, 360f), 0f));
            }
            dressing.SetParent(wall.transform, true); // Fades together with the wall.
        }

        static void Vine(Transform parent, Vector3 at, float height, bool alongX)
        {
            int count = random.Next(4, 8);
            for (int i = 0; i < count; i++)
            {
                float side = R(-0.5f, 0.5f);
                Vector3 offset = alongX ? new Vector3(side, 0f, 0f) : new Vector3(0f, 0f, side);
                Part("Vine Leaves", meshes.Blob(random.Next(3) + 20, 0.3f), i % 3 == 0 ? leafDark : leaf, parent,
                    at + offset + Vector3.up * (height - i * height / 9f), new Vector3(R(0.25f, 0.5f), R(0.25f, 0.55f), R(0.2f, 0.4f)),
                    Quaternion.Euler(0f, R(0f, 360f), 0f));
            }
        }

        static void BuildLedge(Transform world)
        {
            GameObject platform = Part("Ledge", cube, floor, world, new Vector3(-11f, 1f, -9f), new Vector3(10f, 2f, 10f));
            platform.AddComponent<BoxCollider>();
            // Spiral stair climbs from +Z round to the ledge's north edge (z = -4).
            Mesh step = meshes.Wedge(1f, 4.2f, 9f);
            for (int i = 0; i < 10; i++)
            {
                GameObject item = Part("Stair", step, i % 2 == 0 ? stair : stairLight, world, new Vector3(-7f, 0f, -4f),
                    new Vector3(1f, 0.2f * (i + 1), 1f), Quaternion.Euler(0f, -(90f + i * 9f), 0f));
                item.AddComponent<MeshCollider>().sharedMesh = step;
            }
            Tree(world, new Vector3(-14.5f, 2f, -12.5f), 1.1f);
            for (int i = 0; i < 8; i++) Grass(world, new Vector3(R(-15.6f, -10f), 2f, R(-13.6f, -9f)));
            Crate(world, new Vector3(-9f, 2f, -12.8f), 0.9f, 12f);
        }

        static void BuildTower(Transform world)
        {
            Transform tower = new GameObject("Tower").transform;
            tower.SetParent(world, false);
            tower.position = new Vector3(12f, 0f, 3f);
            var solid = tower.gameObject.AddComponent<BoxCollider>();
            solid.center = new Vector3(0f, 5f, 0f);
            solid.size = new Vector3(6.6f, 10f, 6.6f);

            const float half = 3f;
            float[] decks = { 3.2f, 6.4f, 9.4f };
            foreach (int x in new[] { -1, 1 })
                foreach (int z in new[] { -1, 1 })
                    Part("Column", cube, brass, tower, new Vector3(x * half, 4.9f, z * half), new Vector3(0.36f, 9.8f, 0.36f));
            for (int level = 0; level < decks.Length; level++)
            {
                float top = decks[level], bottom = level == 0 ? 0f : decks[level - 1];
                Part("Deck", cube, metal, tower, new Vector3(0f, top, 0f), new Vector3(6.8f, 0.16f, 6.8f));
                for (int side = 0; side < 4; side++)
                {
                    Quaternion turn = Quaternion.Euler(0f, side * 90f, 0f);
                    Part("Beam", cube, brass, tower, turn * new Vector3(0f, top - 0.2f, -half), new Vector3(6.2f, 0.26f, 0.2f), turn);
                    float span = top - bottom;
                    float angle = Mathf.Atan2(span, half * 2f) * Mathf.Rad2Deg;
                    float length = Mathf.Sqrt(span * span + half * half * 4f);
                    foreach (int sign in new[] { -1, 1 })
                        Part("Brace", cube, brass, tower, turn * new Vector3(0f, (top + bottom) / 2f, -half), new Vector3(length, 0.13f, 0.1f),
                            turn * Quaternion.Euler(0f, 0f, sign * angle));
                    Part("Rail", cube, brass, tower, turn * new Vector3(0f, top + 0.95f, -3.3f), new Vector3(6.7f, 0.07f, 0.07f), turn);
                    for (int post = 0; post < 6; post++)
                        Part("Rail Post", cube, brass, tower, turn * new Vector3(-3.3f + post * 1.32f, top + 0.5f, -3.3f), new Vector3(0.06f, 0.95f, 0.06f), turn);
                }
            }

            // Zigzag stair on the camera-facing -X side.
            for (int flight = 0; flight < 3; flight++)
            {
                float bottom = flight == 0 ? 0f : decks[flight - 1];
                float rise = decks[flight] - bottom;
                int direction = flight % 2 == 0 ? 1 : -1;
                float slope = Mathf.Atan2(rise, 5f) * Mathf.Rad2Deg;
                foreach (float x in new[] { -3.5f, -4.5f })
                    Part("Stringer", cube, brass, tower, new Vector3(x, bottom + rise / 2f, 0f), new Vector3(0.08f, 0.22f, Mathf.Sqrt(rise * rise + 25f)),
                        Quaternion.Euler(-slope * direction, 0f, 0f));
                for (int step = 0; step < 11; step++)
                {
                    float t = (step + 0.5f) / 11f;
                    Part("Tread", cube, metal, tower, new Vector3(-4f, bottom + rise * t, (t - 0.5f) * 5f * direction), new Vector3(1f, 0.05f, 0.3f));
                }
            }

            // Tanks, pipes, and cabinets around the base.
            Tank(tower, new Vector3(-1.4f, 0f, -4.6f), 1.15f, 3f);
            Tank(tower, new Vector3(1.5f, 0f, -4.3f), 0.8f, 2.2f);
            Tank(tower, new Vector3(0.6f, 3.3f, 0.4f), 1.3f, 2.4f);
            var tankSolid = tower.gameObject.AddComponent<BoxCollider>();
            tankSolid.center = new Vector3(0.1f, 1.6f, -4.5f);
            tankSolid.size = new Vector3(5.2f, 3.2f, 2.2f);
            for (int i = 0; i < 6; i++)
                Part("Gas Bottle", meshes.Prism(8, 0.2f, 0.2f, 1.3f), i % 2 == 0 ? rust : metal, tower,
                    new Vector3(-3.6f, 0f, -2.6f + i * 0.46f), Vector3.one);
            for (int i = 0; i < 5; i++)
            {
                float x = -2.4f + i * 1.1f;
                Part("Pipe", meshes.Prism(8, 0.1f, 0.1f, 1f), i % 2 == 0 ? rust : brass, tower, new Vector3(x, 0f, -3.1f), new Vector3(1f, R(5f, 9f), 1f));
            }
            Part("Cabinet", cube, metal, tower, new Vector3(3.1f, 0.8f, -4.2f), new Vector3(1.1f, 1.6f, 0.8f));
            Part("Cabinet Light", cube, glow, tower, new Vector3(3.1f, 1.15f, -4.62f), new Vector3(0.7f, 0.3f, 0.03f));

            // Collapsed roof sheets and a mast.
            for (int i = 0; i < 5; i++)
                Part("Roof Sheet", cube, i % 2 == 0 ? stoneDark : rust, tower, new Vector3(-2.4f + i * 1.25f, 11.3f + (i % 2) * 0.12f, 0.2f),
                    new Vector3(1.2f, 0.06f, 6f), Quaternion.Euler(14f, 0f, 6f));
            foreach (int x in new[] { -1, 1 })
                Part("Roof Post", cube, metal, tower, new Vector3(x * 2.6f, 10.3f, 2.4f), new Vector3(0.14f, 1.9f, 0.14f));
            for (int i = 0; i < 9; i++)
                Part("Tower Growth", meshes.Blob(random.Next(3) + 20, 0.3f), i % 2 == 0 ? leaf : leafDark, tower,
                    new Vector3(R(-3.4f, 3f), decks[i % 3] + 0.1f, R(-3.5f, -2.6f)), new Vector3(R(0.4f, 0.8f), R(0.3f, 0.7f), R(0.4f, 0.7f)),
                    Quaternion.Euler(0f, R(0f, 360f), 0f));
        }

        static void Tank(Transform parent, Vector3 at, float radius, float height)
        {
            Part("Tank", meshes.Prism(14, 1f, 1f, 1f), tank, parent, at + Vector3.up * 0.4f, new Vector3(radius, height, radius));
            Part("Tank Cap", meshes.Prism(14, 1f, 0.45f, 0.3f), tank, parent, at + Vector3.up * (0.4f + height), new Vector3(radius, radius, radius));
            foreach (float band in new[] { 0.18f, 0.82f })
                Part("Tank Band", meshes.Prism(14, 1.04f, 1.04f, 0.1f), brass, parent, at + Vector3.up * (0.4f + height * band), new Vector3(radius, 1f, radius));
            for (int i = 0; i < 4; i++)
                Part("Tank Leg", cube, metal, parent, at + Quaternion.Euler(0f, 45f + i * 90f, 0f) * new Vector3(radius * 0.8f, 0.2f, 0f), new Vector3(0.14f, 0.4f, 0.14f));
        }

        static void BuildProps(Transform world)
        {
            Tree(world, new Vector3(-16f, 0f, 9f), 1.5f);
            Tree(world, new Vector3(17.5f, 0f, 13f), 1.3f);
            Tree(world, new Vector3(15f, 0f, -14f), 1.2f);
            Tree(world, new Vector3(-17f, 0f, 1.5f), 0.9f);

            Crate(world, new Vector3(6.4f, 0f, -9f), 1.3f, 20f);
            Crate(world, new Vector3(7.9f, 0f, -8.2f), 0.9f, -12f);
            Crate(world, new Vector3(6.6f, 1.3f, -9f), 0.8f, 40f);
            Barrel(world, new Vector3(4.8f, 0f, -10f), false);
            Barrel(world, new Vector3(9.2f, 0f, -9.6f), false);
            Barrel(world, new Vector3(3.2f, 0.42f, -11.4f), true);
            Barrel(world, new Vector3(3f, 0f, 15.4f), false);
            Barrel(world, new Vector3(3.9f, 0f, 14.9f), false);

            // Fallen wall between the block and the plate: the block has to go around it.
            for (int i = 0; i < 4; i++)
            {
                GameObject chunk = Part("Fallen Wall", cube, i % 2 == 0 ? stone : stoneDark, world, new Vector3(-7.5f + i * 1.7f, 0.45f, 7.4f + (i % 2) * 0.15f),
                    new Vector3(1.75f, 0.9f + (i % 3) * 0.2f, 0.9f), Quaternion.Euler(0f, R(-5f, 5f), R(-3f, 3f)));
                chunk.AddComponent<BoxCollider>();
                Grass(world, chunk.transform.position + new Vector3(0f, -0.45f, -0.8f));
            }

            Lamp(world, new Vector3(-8.2f, 0f, 15.4f));
            Lamp(world, new Vector3(-1.8f, 0f, 15.4f));
            DormantRobot(world, new Vector3(4.6f, 0f, -3.6f));
        }

        static void Tree(Transform world, Vector3 at, float size)
        {
            Transform tree = new GameObject("Tree").transform;
            tree.SetParent(world, false);
            tree.position = at;
            var solid = tree.gameObject.AddComponent<CapsuleCollider>();
            solid.radius = 0.35f * size; solid.height = 4f * size; solid.center = Vector3.up * 2f * size;
            Part("Trunk", meshes.Prism(7, 0.3f, 0.16f, 2.6f), bark, tree, Vector3.zero, Vector3.one * size, Quaternion.Euler(4f, R(0f, 360f), 3f));
            for (int i = 0; i < 7; i++)
                Part("Leaves", meshes.Blob(20 + i % 3, 0.3f), i % 3 == 0 ? leafDark : leaf, tree,
                    new Vector3(R(-0.9f, 0.9f), R(2.3f, 3.5f), R(-0.9f, 0.9f)) * size, Vector3.one * R(0.65f, 1.1f) * size, Quaternion.Euler(0f, R(0f, 360f), 0f));
        }

        static void Crate(Transform world, Vector3 at, float size, float turn)
        {
            GameObject crate = Part("Crate", cube, rust, world, at + Vector3.up * size / 2f, Vector3.one * size, Quaternion.Euler(0f, turn, 0f));
            crate.AddComponent<BoxCollider>();
            foreach (float y in new[] { -0.44f, 0.44f })
                Part("Crate Band", cube, brass, crate.transform, new Vector3(0f, y, 0f), new Vector3(1.04f, 0.1f, 1.04f));
        }

        static void Barrel(Transform world, Vector3 at, bool fallen)
        {
            GameObject barrel = Part("Barrel", meshes.Prism(10, 0.42f, 0.42f, 1.15f), rust, world, at, Vector3.one,
                fallen ? Quaternion.Euler(90f, 35f, 0f) : Quaternion.identity);
            var solid = barrel.AddComponent<CapsuleCollider>();
            solid.radius = 0.42f; solid.height = 1.15f; solid.center = Vector3.up * 0.575f;
            foreach (float y in new[] { 0.3f, 0.75f })
                Part("Barrel Ring", meshes.Prism(10, 0.45f, 0.45f, 0.06f), metal, barrel.transform, Vector3.up * y, Vector3.one);
        }

        static void Lamp(Transform world, Vector3 at)
        {
            Transform lamp = new GameObject("Lab Lamp").transform;
            lamp.SetParent(world, false);
            lamp.position = at;
            var solid = lamp.gameObject.AddComponent<CapsuleCollider>();
            solid.radius = 0.2f; solid.height = 3f; solid.center = Vector3.up * 1.5f;
            Part("Lamp Post", meshes.Prism(6, 0.13f, 0.08f, 2.7f), metal, lamp, Vector3.zero, Vector3.one);
            Part("Lamp Head", meshes.Prism(6, 0.16f, 0.2f, 0.42f), glow, lamp, Vector3.up * 2.7f, Vector3.one);
            Part("Lamp Cap", meshes.Prism(6, 0.32f, 0.05f, 0.24f), metal, lamp, Vector3.up * 3.12f, Vector3.one);
            Light light = PointLight(lamp, new Vector3(0f, 2.5f, -0.6f), 6.5f, 3.2f);
            light.gameObject.AddComponent<FlickerLight>();
        }

        static void DormantRobot(Transform world, Vector3 at)
        {
            Transform robot = new GameObject("Dormant Robot").transform;
            robot.SetParent(world, false);
            robot.SetPositionAndRotation(at, Quaternion.Euler(0f, 215f, 0f));
            var solid = robot.gameObject.AddComponent<CapsuleCollider>();
            solid.radius = 0.55f; solid.height = 2.2f; solid.center = Vector3.up * 1.1f;
            foreach (int x in new[] { -1, 1 })
            {
                Part("Leg", cube, shell, robot, new Vector3(x * 0.25f, 0.45f, 0f), new Vector3(0.24f, 0.9f, 0.28f));
                Part("Arm", cube, shell, robot, new Vector3(x * 0.58f, 1.2f, 0.12f), new Vector3(0.2f, 0.95f, 0.22f), Quaternion.Euler(-18f, 0f, x * 6f));
                Part("Shoulder", meshes.Prism(8, 0.22f, 0.16f, 0.26f), rust, robot, new Vector3(x * 0.56f, 1.55f, 0f), Vector3.one);
            }
            Part("Torso", meshes.Prism(6, 0.34f, 0.5f, 0.8f), shell, robot, new Vector3(0f, 0.9f, 0f), Vector3.one, Quaternion.Euler(8f, 0f, 0f));
            Part("Head", meshes.Prism(8, 0.26f, 0.2f, 0.36f), shell, robot, new Vector3(0f, 1.74f, 0.16f), Vector3.one, Quaternion.Euler(24f, 0f, 0f));
            Part("Visor", cube, metal, robot, new Vector3(0f, 1.86f, 0.4f), new Vector3(0.34f, 0.1f, 0.06f), Quaternion.Euler(24f, 0f, 0f));
            Part("Growth", meshes.Blob(21, 0.3f), leaf, robot, new Vector3(-0.35f, 1.8f, -0.1f), new Vector3(0.35f, 0.25f, 0.35f));
            for (int i = 0; i < 5; i++) Grass(robot, new Vector3(R(-0.8f, 0.8f), 0f, R(-0.7f, 0.7f)));
        }

        static void Grass(Transform parent, Vector3 at) =>
            Part("Grass", meshes.Tuft(random.Next(4)), random.Next(3) == 0 ? leafDark : leaf, parent, at, Vector3.one * R(0.7f, 1.3f),
                Quaternion.Euler(0f, R(0f, 360f), 0f), false);

        static void Boundary(Transform world, Vector3 at, Vector3 size)
        {
            var item = new GameObject("Boundary");
            item.transform.SetParent(world, false);
            item.transform.position = at;
            item.AddComponent<BoxCollider>().size = size;
        }

        // ---------- Player, puzzle, look ----------

        static void BuildPlayer()
        {
            GameObject player = Find("Player");
            player.transform.SetPositionAndRotation(new Vector3(0f, 1f, 0f), Quaternion.Euler(0f, 225f, 0f));
            player.GetComponent<MeshRenderer>().enabled = false;

            PlayerStats stats = Asset<PlayerStats>("CourtyardPlayerStats", s =>
            {
                s.walkSpeed = 4.6f; s.runSpeed = 7.6f; s.dashSpeed = 19f; s.dashTime = 0.2f; s.dashCooldown = 0.45f;
                s.dashBatteryCost = 1f; s.turnSpeed = 1080f; s.acceleration = 55f; s.deceleration = 75f;
                s.carryHoldLocalPosition = new Vector3(0f, 0.3f, 0.95f);
            });

            Transform root = new GameObject("Jar Brain Visual").transform;
            root.SetParent(player.transform, false);
            root.localPosition = Vector3.down;
            Transform body = Pivot("Body", root, new Vector3(0f, 0.42f, 0f));
            Transform wheel = Pivot("Wheel", body, Vector3.zero);
            Part("Tyre", meshes.Prism(12, 0.42f, 0.42f, 0.24f), metal, wheel, new Vector3(0.12f, 0f, 0f), Vector3.one, Quaternion.Euler(0f, 0f, 90f));
            Part("Hub", meshes.Prism(8, 0.2f, 0.2f, 0.3f), brass, wheel, new Vector3(0.15f, 0f, 0f), Vector3.one, Quaternion.Euler(0f, 0f, 90f));
            for (int i = 0; i < 3; i++)
                Part("Spoke", cube, brass, wheel, Vector3.zero, new Vector3(0.27f, 0.07f, 0.74f), Quaternion.Euler(i * 60f, 0f, 0f));
            foreach (int x in new[] { -1, 1 })
            {
                Part("Fork", cube, brass, body, new Vector3(x * 0.22f, 0.2f, 0f), new Vector3(0.07f, 0.55f, 0.16f));
                Part("Arm", cube, metal, body, new Vector3(x * 0.46f, 0.58f, 0.12f), new Vector3(0.09f, 0.1f, 0.42f), Quaternion.Euler(22f, x * -8f, 0f));
                Part("Hand", meshes.Prism(6, 0.09f, 0.07f, 0.12f), brass, body, new Vector3(x * 0.43f, 0.47f, 0.32f), Vector3.one);
                Part("Eye", meshes.Prism(8, 0.075f, 0.075f, 0.05f), glow, body, new Vector3(x * 0.13f, 0.66f, 0.36f), Vector3.one, Quaternion.Euler(90f, 0f, 0f));
            }
            Part("Hull", meshes.Prism(8, 0.26f, 0.42f, 0.5f), shell, body, new Vector3(0f, 0.38f, 0f), Vector3.one);
            Part("Collar", meshes.Prism(10, 0.46f, 0.46f, 0.09f), brass, body, new Vector3(0f, 0.88f, 0f), Vector3.one);
            Part("Battery Pack", cube, rust, body, new Vector3(0f, 0.64f, -0.42f), new Vector3(0.4f, 0.42f, 0.18f));
            Part("Battery Light", cube, glow, body, new Vector3(0f, 0.64f, -0.52f), new Vector3(0.09f, 0.3f, 0.02f));
            Part("Jar", meshes.Prism(12, 0.4f, 0.4f, 0.36f), glass, body, new Vector3(0f, 0.96f, 0f), Vector3.one, null, false);
            Part("Jar Dome", meshes.Prism(12, 0.4f, 0.17f, 0.2f), glass, body, new Vector3(0f, 1.32f, 0f), Vector3.one, null, false);
            Transform brainPivot = Pivot("Brain", body, new Vector3(0f, 1.2f, 0f));
            foreach (int x in new[] { -1, 1 })
                Part("Lobe", meshes.Blob(30, 0.12f), brain, brainPivot, new Vector3(x * 0.115f, 0f, 0f), new Vector3(0.155f, 0.2f, 0.27f));
            Part("Lid", meshes.Prism(10, 0.18f, 0.12f, 0.09f), brass, body, new Vector3(0f, 1.52f, 0f), Vector3.one);
            Part("Aerial", meshes.Prism(5, 0.02f, 0.012f, 0.3f), metal, body, new Vector3(0.05f, 1.6f, -0.03f), Vector3.one, Quaternion.Euler(-10f, 0f, -8f));
            PointLight(body, new Vector3(0f, 0.7f, 0.9f), 3f, 0.45f);

            Transform trailPoint = Pivot("Dash Trail", root, new Vector3(0f, 0.9f, 0f));
            var dash = trailPoint.gameObject.AddComponent<TrailRenderer>();
            dash.sharedMaterial = trail;
            dash.time = 0.22f; dash.startWidth = 0.75f; dash.endWidth = 0f; dash.minVertexDistance = 0.05f;
            dash.startColor = new Color(0.45f, 1f, 0.85f, 0.55f); dash.endColor = new Color(0.45f, 1f, 0.85f, 0f);
            dash.shadowCastingMode = ShadowCastingMode.Off;
            dash.emitting = false;

            var visual = root.gameObject.AddComponent<PlayerVisual>();
            Wire(visual, "player", player.GetComponent<PlayerController>());
            Wire(visual, "config", Asset<PlayerVisualConfig>("PlayerVisualConfig", _ => { }));
            Wire(visual, "body", body);
            Wire(visual, "wheel", wheel);
            Wire(visual, "brain", brainPivot);
            Wire(visual, "dashTrail", dash);

            GameObject cameraObject = Find("Main Camera");
            CameraRigConfig rig = Asset<CameraRigConfig>("CourtyardCamera", c =>
            {
                c.lockedAngle = true; c.pitch = 48f; c.yaw = 45f; c.distance = 23f; c.smoothTime = 0.32f; c.lookAtHeight = 0.1f;
            });
            var follow = cameraObject.GetComponent<FixedFollowCamera>();
            Wire(follow, "config", rig);
            var fader = cameraObject.AddComponent<OccluderFader>();
            Wire(fader, "target", player.transform);
            Wire(fader, "config", rig);
            Wire(player.GetComponent<PlayerController>(), "stats", stats);
            Wire(player.GetComponent<PlayerController>(), "view", cameraObject.transform);
            Wire(player.GetComponent<PushPullGrabber>(), "cameraRig", follow);
            follow.SnapToTarget();
        }

        static void BuildPuzzle(Transform world)
        {
            GameObject respawn = Find("Room Respawn Point");
            respawn.transform.SetPositionAndRotation(new Vector3(0f, 1f, 0f), Quaternion.Euler(0f, 225f, 0f));
            Wire(respawn.GetComponent<RespawnPoint>(), "areaId", "courtyard");
            Wire(Find("Respawn Manager").GetComponent<RespawnManager>(), "currentAreaId", "courtyard");

            PushableConfig config = Asset<PushableConfig>("CourtyardBlock", c =>
            {
                c.mass = 0.8f; c.moveSpeed = 3f; c.acceleration = 14f; c.deceleration = 24f; c.grabRange = 1.9f;
            });
            GameObject block = Find("Push Pull Block");
            block.name = "Power Crate";
            block.transform.SetPositionAndRotation(new Vector3(-5f, 0.65f, 3.5f), Quaternion.identity);
            block.transform.localScale = Vector3.one * 1.3f;
            block.GetComponent<MeshRenderer>().sharedMaterial = brass;
            Wire(block.GetComponent<Pushable>(), "config", config);
            foreach (float y in new[] { -0.42f, 0.42f })
                Part("Band", cube, metal, block.transform, new Vector3(0f, y, 0f), new Vector3(1.03f, 0.12f, 1.03f), null, false);
            foreach (float turn in new[] { 0f, 90f })
                Part("Core", cube, glow, block.transform, Vector3.zero, new Vector3(0.32f, 0.32f, 1.02f), Quaternion.Euler(0f, turn, 0f), false);

            GameObject gateObject = Find("Room Exit Door");
            gateObject.name = "Courtyard Door";
            gateObject.transform.position = new Vector3(-5f, 1.7f, 17f);
            GameObject closed = Find("Closed Visual");
            closed.transform.localPosition = Vector3.zero;
            closed.transform.localScale = new Vector3(3f, 3.4f, 0.4f);
            closed.GetComponent<MeshRenderer>().sharedMaterial = metal;
            closed.GetComponent<BoxCollider>().enabled = false; // The Blocker child is the solid part.
            Part("Door Strip", cube, glow, closed.transform, new Vector3(0f, 0.1f, -0.52f), new Vector3(0.05f, 0.7f, 0.05f), null, false);
            foreach (float y in new[] { -0.35f, 0.35f })
                Part("Door Bar", cube, brass, closed.transform, new Vector3(0f, y, -0.5f), new Vector3(0.96f, 0.07f, 0.15f), null, false);
            GameObject blocker = Find("Blocker");
            blocker.transform.localPosition = Vector3.zero;
            blocker.transform.localScale = Vector3.one;
            blocker.GetComponent<BoxCollider>().center = Vector3.zero;
            blocker.GetComponent<BoxCollider>().size = new Vector3(3.1f, 3.4f, 0.6f);
            var gate = gateObject.GetComponent<PuzzleGate>();
            SetGate(gate, PlateFlag, "door.courtyard_exit", "No handle. Something heavy must rest on that floor plate.", 3.5f);
            Plate(world, new Vector3(2f, 0f, 11.5f), PlateFlag, gate);

            // Rewards and pickups.
            GameObject log = Part("Research Log", meshes.Prism(6, 0.22f, 0.3f, 0.5f), glow, world, new Vector3(-5f, 0.9f, 20.6f), Vector3.one, null, false);
            log.AddComponent<SphereCollider>().isTrigger = true;
            Wire(log.AddComponent<FlagPickup>(), "flag", "log.courtyard_tower");
            Part("Pedestal", meshes.Prism(6, 0.5f, 0.38f, 0.75f), stoneDark, world, new Vector3(-5f, 0f, 20.6f), Vector3.one);
            PointLight(world, new Vector3(-5f, 1.8f, 20.2f), 6f, 5f);

            GameObject wheelPickup = Find("Wheel Base Pickup");
            wheelPickup.transform.position = new Vector3(-12.5f, 2.5f, -9.5f);
            wheelPickup.transform.rotation = Quaternion.Euler(0f, 30f, 90f);
            wheelPickup.GetComponent<MeshFilter>().sharedMesh = meshes.Prism(12, 0.6f, 0.6f, 0.3f);
            wheelPickup.GetComponent<MeshRenderer>().sharedMaterial = brass;

            GameObject canister = Find("Carryable Canister");
            canister.transform.position = new Vector3(5f, 0.6f, 1f);
            canister.GetComponent<MeshRenderer>().sharedMaterial = tank;
        }

        internal static void SetGate(PuzzleGate gate, string requiredFlag, string openFlag, string thought, float drop)
        {
            var serialized = new SerializedObject(gate);
            SerializedProperty flags = serialized.FindProperty("requiredFlags");
            flags.arraySize = 1;
            flags.GetArrayElementAtIndex(0).stringValue = requiredFlag;
            serialized.FindProperty("flagOnOpen").stringValue = openFlag;
            serialized.FindProperty("lockedThought").stringValue = thought;
            serialized.FindProperty("openSeconds").floatValue = 1.6f;
            serialized.FindProperty("openDrop").floatValue = drop;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        internal static Transform Plate(Transform world, Vector3 at, string flag, PuzzleGate gate)
        {
            Transform plate = Pivot("Pressure Plate", world, at);
            Part("Frame", cube, metal, plate, new Vector3(0f, 0.02f, 0f), new Vector3(2.3f, 0.04f, 2.3f));
            GameObject moving = Part("Plate", cube, rust, plate, new Vector3(0f, 0.05f, 0f), new Vector3(1.9f, 0.08f, 1.9f), null, false);
            foreach (float turn in new[] { 45f, 135f })
                Part("Engraving", cube, brass, moving.transform, new Vector3(0f, 0.52f, 0f), new Vector3(0.95f, 0.05f, 0.07f), Quaternion.Euler(0f, turn, 0f), false);
            GameObject lit = Part("Pressed Glow", cube, glow, plate, new Vector3(0f, 0.045f, 0f), new Vector3(2.12f, 0.02f, 2.12f), null, false);
            lit.SetActive(false);
            var trigger = plate.gameObject.AddComponent<BoxCollider>();
            trigger.isTrigger = true;
            trigger.center = Vector3.up * 0.3f;
            trigger.size = new Vector3(0.6f, 0.5f, 0.6f); // Small, so the block must sit well onto the plate.
            var pressure = plate.gameObject.AddComponent<PressurePlate>();
            Wire(pressure, "flag", flag);
            Wire(pressure, "plate", moving.transform);
            Wire(pressure, "pressedGlow", lit);
            var pressed = new UnityEvent();
            UnityEventTools.AddPersistentListener(pressed, gate.Interact);
            typeof(PressurePlate).GetField("onPressed", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(pressure, pressed);
            EditorUtility.SetDirty(pressure);
            return plate;
        }

        static void BuildLook()
        {
            Light sun = Find("Directional Light").GetComponent<Light>();
            sun.transform.rotation = Quaternion.Euler(26f, 152f, 0f);
            sun.useColorTemperature = false;
            sun.color = new Color(1f, 0.87f, 0.7f);
            sun.intensity = 1.55f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 1f;
            sun.GetUniversalAdditionalLightData().softShadowQuality = SoftShadowQuality.High;
            RenderSettings.sun = sun;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.52f, 0.55f, 0.74f);
            RenderSettings.ambientEquatorColor = new Color(0.46f, 0.47f, 0.62f);
            RenderSettings.ambientGroundColor = new Color(0.4f, 0.36f, 0.4f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.79f, 0.67f, 0.57f);
            RenderSettings.fogStartDistance = 28f;
            RenderSettings.fogEndDistance = 75f;

            GameObject cameraObject = Find("Main Camera");
            var camera = cameraObject.GetComponent<Camera>();
            camera.fieldOfView = 34f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = RenderSettings.fogColor;
            camera.farClipPlane = 120f;
            var data = camera.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = true;
            data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;

            Volume volume = Find("Global Volume").GetComponent<Volume>();
            volume.sharedProfile = CreateProfile();
            var focus = cameraObject.AddComponent<DofFocus>();
            Wire(focus, "volume", volume);
            Wire(focus, "player", Find("Player").transform);
        }

        static VolumeProfile CreateProfile()
        {
            string path = DataFolder + "/CourtyardProfile.asset";
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if (profile != null) return profile;
            profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, path);
            var dof = profile.Add<DepthOfField>(false);
            dof.mode.Override(DepthOfFieldMode.Bokeh);
            dof.focusDistance.Override(23f);
            dof.focalLength.Override(230f);
            dof.aperture.Override(4f);
            var blur = profile.Add<MotionBlur>(false);
            blur.intensity.Override(0.35f);
            blur.quality.Override(MotionBlurQuality.Medium);
            profile.Add<Tonemapping>(false).mode.Override(TonemappingMode.Neutral);
            var color = profile.Add<ColorAdjustments>(false);
            color.postExposure.Override(0.1f);
            color.contrast.Override(10f);
            color.saturation.Override(-12f);
            var bloom = profile.Add<Bloom>(false);
            bloom.intensity.Override(0.45f);
            bloom.threshold.Override(1f);
            profile.Add<Vignette>(false).intensity.Override(0.24f);
            foreach (VolumeComponent item in profile.components) AssetDatabase.AddObjectToAsset(item, profile);
            EditorUtility.SetDirty(profile);
            return profile;
        }

        // ---------- Helpers ----------

        internal static void CreateMaterials()
        {
            cube = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
            floor = Stylized("Floor", new Color(0.66f, 0.55f, 0.47f), m => { m.SetFloat("_TileSize", 1.5f); m.SetFloat("_TopAmount", 0.2f); m.SetFloat("_LowHeight", 0.01f); m.SetColor("_LowColor", Color.white); });
            stair = Stylized("Stair", new Color(0.6f, 0.49f, 0.41f), _ => { });
            stairLight = Stylized("Stair Light", new Color(0.72f, 0.61f, 0.5f), _ => { });
            stone = Stylized("Stone", new Color(0.64f, 0.52f, 0.42f), m => m.SetFloat("_TopAmount", 0.35f));
            stoneDark = Stylized("Stone Dark", new Color(0.46f, 0.39f, 0.36f), m => m.SetFloat("_TopAmount", 0.4f));
            metal = Stylized("Dark Metal", new Color(0.2f, 0.19f, 0.22f), m => m.SetFloat("_Gloss", 0.15f));
            brass = Stylized("Brass", new Color(0.62f, 0.46f, 0.25f), m => m.SetFloat("_Gloss", 0.2f));
            tank = Stylized("Tank", new Color(0.72f, 0.6f, 0.44f), m => m.SetFloat("_Gloss", 0.45f));
            rust = Stylized("Rust", new Color(0.43f, 0.24f, 0.16f), m => m.SetFloat("_BlotchStrength", 0.25f));
            leaf = Stylized("Leaf", new Color(0.4f, 0.46f, 0.22f), m => m.SetFloat("_BlotchStrength", 0.2f));
            leafDark = Stylized("Leaf Dark", new Color(0.28f, 0.36f, 0.21f), m => m.SetFloat("_BlotchStrength", 0.2f));
            bark = Stylized("Bark", new Color(0.33f, 0.25f, 0.21f), _ => { });
            shell = Stylized("Shell", new Color(0.8f, 0.76f, 0.68f), m => m.SetFloat("_Gloss", 0.15f));
            brain = Stylized("Brain", new Color(0.86f, 0.5f, 0.5f), m => m.SetColor("_EmissionColor", new Color(0.12f, 0.05f, 0.06f)));
            glow = Stylized("Teal Glow", new Color(0.1f, 0.4f, 0.36f), m => m.SetColor("_EmissionColor", new Color(0.35f, 2.2f, 1.8f)));
            glass = Transparent("Glass", "Universal Render Pipeline/Lit", new Color(0.55f, 0.95f, 0.88f, 0.22f), m => m.SetFloat("_Smoothness", 0.92f));
            trail = Transparent("Dash Trail", "Universal Render Pipeline/Particles/Unlit", Color.white, _ => { });
        }

        internal static Material Stylized(string name, Color color, System.Action<Material> setup) => MaterialAsset(name, "Game/StylizedLit", m =>
        {
            m.SetColor("_BaseColor", color);
            setup(m);
        });

        static Material Transparent(string name, string shader, Color color, System.Action<Material> setup) => MaterialAsset(name, shader, m =>
        {
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 0f);
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f);
            m.SetOverrideTag("RenderType", "Transparent");
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = (int)RenderQueue.Transparent;
            m.SetColor("_BaseColor", color);
            setup(m);
        });

        static Material MaterialAsset(string name, string shaderName, System.Action<Material> setup)
        {
            string path = $"{MaterialFolder}/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null) return material;
            Shader shader = Shader.Find(shaderName);
            if (shader == null) throw new System.InvalidOperationException($"Shader '{shaderName}' was not found.");
            material = new Material(shader);
            setup(material);
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        static T Asset<T>(string name, System.Action<T> setup) where T : ScriptableObject
        {
            string path = $"{DataFolder}/{name}.asset";
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) return asset;
            asset = ScriptableObject.CreateInstance<T>();
            setup(asset);
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        internal static GameObject Part(string name, Mesh mesh, Material material, Transform parent, Vector3 position, Vector3 scale,
            Quaternion? rotation = null, bool castShadow = true)
        {
            var item = new GameObject(name);
            item.transform.SetParent(parent, false);
            item.transform.localPosition = position;
            item.transform.localRotation = rotation ?? Quaternion.identity;
            item.transform.localScale = scale;
            item.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = item.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = castShadow ? ShadowCastingMode.On : ShadowCastingMode.Off;
            return item;
        }

        internal static Transform Pivot(string name, Transform parent, Vector3 position)
        {
            Transform item = new GameObject(name).transform;
            item.SetParent(parent, false);
            item.localPosition = position;
            return item;
        }

        internal static Light PointLight(Transform parent, Vector3 position, float range, float intensity)
        {
            var light = Pivot("Teal Light", parent, position).gameObject.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(0.4f, 1f, 0.86f);
            light.range = range;
            light.intensity = intensity;
            return light;
        }

        internal static GameObject Find(string name)
        {
            foreach (GameObject root in SceneManager.GetActiveScene().GetRootGameObjects())
                foreach (Transform item in root.GetComponentsInChildren<Transform>(true))
                    if (item.name == name) return item.gameObject;
            throw new System.InvalidOperationException($"'{name}' is missing from {SourceScene}.");
        }

        internal static void Wire(Object target, string field, object value)
        {
            var serialized = new SerializedObject(target);
            SerializedProperty property = serialized.FindProperty(field);
            if (property == null) throw new System.InvalidOperationException($"{target.GetType().Name} has no field '{field}'.");
            if (value is string text) property.stringValue = text;
            else property.objectReferenceValue = (Object)value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        static float R(float min, float max) => min + (float)random.NextDouble() * (max - min);
    }
}
