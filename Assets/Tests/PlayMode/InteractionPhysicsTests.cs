using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

namespace Game.Interaction.PlayMode.Tests
{
    public class InteractionPhysicsTests
    {
        readonly List<UnityEngine.Object> cleanup = new List<UnityEngine.Object>();
        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            foreach (var item in cleanup) if (item != null) UnityEngine.Object.Destroy(item);
            cleanup.Clear();
            InvokeStatic(TypeOf("Game.Core.GameState"), "Clear");
            yield return null;
        }

        [UnityTest]
        public IEnumerator FailedIntroDialogueReleasesItsLockAndClearsTheScreen()
        {
            InvokeStatic(TypeOf("Game.Core.GameState"), "Clear");
            Component player = CreatePlayer(Vector3.zero);
            GameObject runnerObject = new GameObject("Test Dialogue Runner");
            cleanup.Add(runnerObject);
            Component runner = runnerObject.AddComponent(TypeOf("Game.Dialogue.DialogueRunner"));

            GameObject boxObject = new GameObject("Test Dialogue Box");
            cleanup.Add(boxObject);
            boxObject.SetActive(false);
            Component box = boxObject.AddComponent(TypeOf("Game.UI.DialogueBox"));
            Set(box, "runner", runner);
            boxObject.SetActive(true);

            GameObject introObject = new GameObject("Test Intro");
            cleanup.Add(introObject);
            introObject.SetActive(false);
            var screen = introObject.AddComponent<CanvasGroup>();
            Component intro = introObject.AddComponent(TypeOf("Game.UI.IntroSequence"));
            Set(intro, "blackScreen", screen);
            Set(intro, "player", player);
            Set(intro, "dialogueRunner", runner);
            Type lineType = TypeOf("Game.Dialogue.DialogueLine");
            Array lines = Array.CreateInstance(lineType, 4);
            for (int i = 0; i < lines.Length; i++)
            {
                var line = NewAsset("Game.Dialogue.DialogueLine");
                Set(line, "id", $"test.intro.{i}");
                Set(line, "text", "test");
                lines.SetValue(line, i);
            }
            Set(intro, "lines", lines);

            LogAssert.Expect(LogType.Error, "DialogueBox requires a text reference.");
            LogAssert.Expect(LogType.Error, "Intro dialogue did not complete; the intro can be retried when the sequence is enabled again.");
            introObject.SetActive(true);
            for (int frame = 0; frame < 5; frame++) yield return null;

            Assert.That(Get<bool>(player, "ControlEnabled"), Is.True);
            Assert.That(screen.alpha, Is.Zero);
            Assert.That(screen.blocksRaycasts, Is.False);
            Assert.That(InvokeStatic<bool>(TypeOf("Game.Core.GameState"), "Has", "intro.done"), Is.False);
        }

        [UnityTest]
        public IEnumerator DisablingSightManagerDuringSightWaitReleasesItsLock()
        {
            InvokeStatic(TypeOf("Game.Core.GameState"), "Clear");
            Component player = CreatePlayer(Vector3.zero);
            var volume = CreateVolumeWithSightOverrides();
            GameObject senseObject = new GameObject("Test Sense Manager");
            cleanup.Add(senseObject);
            senseObject.SetActive(false);
            Component sense = senseObject.AddComponent(TypeOf("Game.Senses.SenseManager"));
            Set(sense, "player", player);
            Set(sense, "volume", volume);
            senseObject.SetActive(true);
            yield return null;
            yield return null;

            Assert.That(Get<bool>(player, "ControlEnabled"), Is.False);
            ((Behaviour)sense).enabled = false;

            Assert.That(Get<bool>(player, "ControlEnabled"), Is.True);
        }

        [UnityTest]
        public IEnumerator InventoryOpensOnFirstUsableButtonAndRestoresSelectionOnClose()
        {
            Component player = CreatePlayer(Vector3.zero);
            var part = NewAsset("Game.Parts.PartData");
            Set(part, "id", "test.part");
            Set(part, "displayName", "Test Part");
            Set(part, "slotCost", 1);
            object inventoryData = Get<object>(player, "Inventory");
            Assert.That(Invoke<bool>(inventoryData, "Add", part), Is.True);

            GameObject eventSystemObject = new GameObject("Test Event System");
            cleanup.Add(eventSystemObject);
            eventSystemObject.AddComponent(TypeOf("UnityEngine.EventSystems.EventSystem"));
            eventSystemObject.AddComponent(TypeOf("UnityEngine.InputSystem.UI.InputSystemUIInputModule"));

            var controls = ScriptableObject.CreateInstance<InputActionAsset>();
            cleanup.Add(controls);
            var playerMap = new InputActionMap("Player");
            playerMap.AddAction("Inventory", InputActionType.Button);
            controls.AddActionMap(playerMap);

            var canvasObject = new GameObject("Test Inventory Canvas", typeof(Canvas));
            cleanup.Add(canvasObject);
            canvasObject.SetActive(false);
            Component inventory = canvasObject.AddComponent(TypeOf("Game.UI.InventoryUI"));
            Set(inventory, "player", player);
            Set(inventory, "controls", controls);
            canvasObject.SetActive(true);
            yield return null;

            Type eventSystemType = TypeOf("UnityEngine.EventSystems.EventSystem");
            object eventSystem = eventSystemType.GetProperty("current", BindingFlags.Static | BindingFlags.Public).GetValue(null);
            GameObject previousSelection = Get<GameObject>(eventSystem, "currentSelectedGameObject");
            Invoke(inventory, "SetOpen", true);
            Assert.That(Get<GameObject>(eventSystem, "currentSelectedGameObject").name, Does.Contain("Test Part"));
            Assert.That(Get<bool>(player, "ControlEnabled"), Is.False);

            GameObject row = Get<GameObject>(eventSystem, "currentSelectedGameObject");
            object onClick = Get<object>(row.GetComponent(TypeOf("UnityEngine.UI.Button")), "onClick");
            onClick.GetType().GetMethod("Invoke", Type.EmptyTypes).Invoke(onClick, null);
            yield return null;
            GameObject equippedRow = Get<GameObject>(eventSystem, "currentSelectedGameObject");
            Assert.That(equippedRow != null && equippedRow.name.EndsWith("Unequip"), Is.True, "Equipping must keep the row selected.");

            Invoke(inventory, "SetOpen", false);
            Invoke(inventory, "SetOpen", true);
            yield return null;
            Assert.That(Get<GameObject>(eventSystem, "currentSelectedGameObject") != null, Is.True, "Reopening must select a live row.");

            Invoke(inventory, "SetOpen", false);
            Assert.That(Get<bool>(player, "ControlEnabled"), Is.True);
            Assert.That(Get<GameObject>(eventSystem, "currentSelectedGameObject"), Is.SameAs(previousSelection));
        }

        [UnityTest]
        public IEnumerator MissingRespawnPointUsesSceneStartInsteadOfThrowing()
        {
            Component player = CreatePlayer(new Vector3(2f, 1f, 3f));
            Component battery = player.GetComponent(TypeOf("Game.Player.Battery"));
            var config = NewAsset("Game.World.RespawnConfig");
            GameObject managerObject = new GameObject("Test Respawn Manager");
            cleanup.Add(managerObject);
            managerObject.SetActive(false);
            Component manager = managerObject.AddComponent(TypeOf("Game.World.RespawnManager"));
            Set(manager, "player", player);
            Set(manager, "battery", battery);
            Set(manager, "config", config);
            Set(manager, "currentAreaId", "missing-area");
            managerObject.SetActive(true);
            yield return null;

            player.transform.position = Vector3.zero;
            LogAssert.Expect(LogType.Warning, "No RespawnPoint is registered for area 'missing-area'; using the scene start position.");
            Invoke(manager, "TeleportToCurrentRespawnPoint");

            Assert.That(Vector3.Distance(player.transform.position, new Vector3(2f, 1f, 3f)), Is.LessThan(0.001f));
        }

        Component CreateVolumeWithSightOverrides()
        {
            Type profileType = Type.GetType("UnityEngine.Rendering.VolumeProfile, Unity.RenderPipelines.Core.Runtime", true);
            Type volumeType = Type.GetType("UnityEngine.Rendering.Volume, Unity.RenderPipelines.Core.Runtime", true);
            var profile = ScriptableObject.CreateInstance(profileType);
            cleanup.Add(profile);
            AddVolumeOverride(profile, "UnityEngine.Rendering.Universal.DepthOfField, Unity.RenderPipelines.Universal.Runtime");
            AddVolumeOverride(profile, "UnityEngine.Rendering.Universal.Vignette, Unity.RenderPipelines.Universal.Runtime");
            AddVolumeOverride(profile, "UnityEngine.Rendering.Universal.ColorAdjustments, Unity.RenderPipelines.Universal.Runtime");

            var volumeObject = new GameObject("Test Volume");
            cleanup.Add(volumeObject);
            Component volume = volumeObject.AddComponent(volumeType);
            volumeType.GetProperty("profile").SetValue(volume, profile);
            return volume;
        }

        static void AddVolumeOverride(ScriptableObject profile, string componentTypeName)
        {
            Type componentType = Type.GetType(componentTypeName, true);
            var add = profile.GetType().GetMethods(BindingFlags.Instance | BindingFlags.Public)
                .First(method => method.Name == "Add" && method.IsGenericMethodDefinition && method.GetParameters().Length == 1)
                .MakeGenericMethod(componentType);
            add.Invoke(profile, new object[] { true });
        }

        [UnityTest]
        public IEnumerator DroppedCarryableLandsAboveFloorAndRestsInThreeLayouts()
        {
            for (int scenario = 0; scenario < 3; scenario++)
            {
                CreateFloor();
                if (scenario == 1) CreateBox(new Vector3(1.25f, 1f, 1.5f), new Vector3(0.3f, 2f, 2f));
                if (scenario == 2) CreateBox(new Vector3(0f, 0.25f, 1.6f), new Vector3(3f, 0.5f, 3f));
                Component player = CreatePlayer(new Vector3(0f, 1f, 0f));
                Component item = CreateCarryable(new Vector3(0f, 2f, 0f));
                Assert.That(Invoke<bool>(item, "PickUp", player), Is.True);
                Assert.That(Invoke<bool>(item, "Release", player, false), Is.True);

                for (int step = 0; step < 120; step++) yield return new WaitForFixedUpdate();
                var collider = item.GetComponent<CapsuleCollider>();
                var body = item.GetComponent<Rigidbody>();
                Assert.That(collider.bounds.min.y, Is.GreaterThanOrEqualTo(scenario == 2 ? 0.5f : 0f));
                Assert.That(body.linearVelocity.magnitude, Is.LessThan(0.1f));
                Assert.That(body.IsSleeping() || body.linearVelocity.magnitude < 0.1f, Is.True);
                foreach (var itemToDestroy in cleanup) if (itemToDestroy != null) UnityEngine.Object.Destroy(itemToDestroy);
                cleanup.Clear();
                yield return null;
            }
        }

        [UnityTest]
        public IEnumerator ThrownCarryableLeavesPlayerAndLandsAboveFloor()
        {
            CreateFloor();
            Component player = CreatePlayer(new Vector3(0f, 1f, 0f));
            Component item = CreateCarryable(new Vector3(0f, 2f, 0f));
            Assert.That(Invoke<bool>(item, "PickUp", player), Is.True);
            Assert.That(Invoke<bool>(item, "Release", player, true), Is.True);
            Vector3 thrownFrom = player.transform.position;
            for (int step = 0; step < 300; step++) yield return new WaitForFixedUpdate();
            var collider = item.GetComponent<CapsuleCollider>();
            var body = item.GetComponent<Rigidbody>();
            Assert.That(Vector3.Distance(item.transform.position, thrownFrom), Is.GreaterThan(1f));
            Assert.That(collider.bounds.min.y, Is.GreaterThanOrEqualTo(0f));
            Assert.That(body.linearVelocity.magnitude, Is.LessThan(0.15f));
        }

        GameObject CreateFloor()
        {
            var floor = new GameObject("Test Floor");
            cleanup.Add(floor);
            floor.transform.position = new Vector3(0f, -0.25f, 0f);
            floor.transform.localScale = new Vector3(30f, 0.5f, 30f);
            floor.AddComponent<BoxCollider>();
            return floor;
        }

        GameObject CreateBox(Vector3 position, Vector3 size)
        {
            var box = new GameObject("Test Support");
            cleanup.Add(box);
            box.transform.position = position;
            box.transform.localScale = size;
            box.AddComponent<BoxCollider>();
            return box;
        }

        Component CreatePlayer(Vector3 position)
        {
            var go = new GameObject("Test Player");
            cleanup.Add(go);
            go.SetActive(false);
            go.transform.position = position;
            go.AddComponent<CharacterController>();
            var batteryConfig = NewAsset("Game.Player.BatteryConfig");
            var battery = go.AddComponent(TypeOf("Game.Player.Battery"));
            Set(battery, "config", batteryConfig);
            var stats = NewAsset("Game.Player.PlayerStats");
            var controller = go.AddComponent(TypeOf("Game.Player.PlayerController"));
            Set(controller, "stats", stats);
            Set(controller, "move", ActionReference("Move", InputActionType.Value));
            Set(controller, "run", ActionReference("Run", InputActionType.Button));
            Set(controller, "dash", ActionReference("Dash", InputActionType.Button));
            go.SetActive(true);
            return controller;
        }

        Component CreateCarryable(Vector3 position)
        {
            var go = new GameObject("Test Carryable");
            cleanup.Add(go);
            go.SetActive(false);
            go.transform.position = position;
            go.AddComponent<Rigidbody>();
            go.AddComponent<CapsuleCollider>();
            var config = NewAsset("Game.Puzzle.CarryConfig");
            Set(config, "mass", 0.25f);
            Set(config, "drag", 1f); // Mass and drag match CarryableLightConfig.
            Set(config, "dropSearchRadius", 0.8f);
            Set(config, "killPlaneY", -100f);
            var item = go.AddComponent(TypeOf("Game.Puzzle.CarryableItem"));
            Set(item, "config", config);
            go.SetActive(true);
            return item;
        }

        UnityEngine.Object NewAsset(string typeName)
        {
            var asset = ScriptableObject.CreateInstance(TypeOf(typeName));
            cleanup.Add(asset);
            return asset;
        }

        InputActionReference ActionReference(string name, InputActionType type)
        {
            var asset = ScriptableObject.CreateInstance<InputActionAsset>();
            var map = new InputActionMap("Player");
            var action = map.AddAction(name, type);
            asset.AddActionMap(map);
            var reference = InputActionReference.Create(action);
            cleanup.Add(asset);
            cleanup.Add(reference);
            return reference;
        }

        static Type TypeOf(string name)
        {
            foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                try
                {
                    var type = assembly.GetType(name, false);
                    if (type != null) return type;
                }
                catch (TypeLoadException) { }
            }
            throw new TypeLoadException($"Could not find test type '{name}'.");
        }

        static void Set(object target, string name, object value) =>
            target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).SetValue(target, value);

        static T Get<T>(object target, string name) =>
            (T)target.GetType().GetProperty(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).GetValue(target);

        static void InvokeStatic(Type type, string name, params object[] args) =>
            type.GetMethod(name, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic).Invoke(null, args);

        static T InvokeStatic<T>(Type type, string name, params object[] args) =>
            (T)type.GetMethod(name, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic).Invoke(null, args);

        static T Invoke<T>(object target, string name, params object[] args) =>
            (T)target.GetType().GetMethod(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).Invoke(target, args);

        static void Invoke(object target, string name, params object[] args) =>
            target.GetType().GetMethod(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).Invoke(target, args);
    }
}
