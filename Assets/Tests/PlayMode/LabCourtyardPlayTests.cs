#if UNITY_EDITOR
using System;
using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Game.Interaction.PlayMode.Tests
{
    /// Plays LabCourtyard through a virtual gamepad. SaveCoordinator is disabled so real saves are never touched.
    public class LabCourtyardPlayTests
    {
        const string ScenePath = "Assets/Scenes/LabCourtyard.unity";
        Gamepad pad;
        Component player;
        InputSettings.BackgroundBehavior background;
        InputSettings.EditorInputBehaviorInPlayMode editorInput;

        [UnitySetUp]
        public IEnumerator Load()
        {
            GameStateCall("Clear");
            background = InputSystem.settings.backgroundBehavior;
            editorInput = InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            pad = InputSystem.AddDevice<Gamepad>();
            SceneManager.sceneLoaded += DisableSaving;
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
            SceneManager.sceneLoaded -= DisableSaving;
            Assert.That(((Behaviour)Single("Game.Core.SaveCoordinator")).enabled, Is.False);
            player = Single("Game.Player.PlayerController");
            yield return null;
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator Unload()
        {
            Time.captureFramerate = 0;
            if (pad != null) InputSystem.RemoveDevice(pad);
            InputSystem.settings.backgroundBehavior = background;
            InputSystem.settings.editorInputBehaviorInPlayMode = editorInput;
            GameStateCall("Clear");
            yield return CloseScene();
        }

        static IEnumerator CloseScene()
        {
            Scene empty = SceneManager.CreateScene("Empty " + Guid.NewGuid());
            Scene loaded = SceneManager.GetActiveScene();
            SceneManager.SetActiveScene(empty);
            yield return SceneManager.UnloadSceneAsync(loaded);
        }

        [UnityTest]
        public IEnumerator StickUpMovesThePlayerUpTheScreenAndCameraKeepsItsAngle()
        {
            Transform view = Camera.main.transform;
            Quaternion angle = view.rotation;
            Vector3 start = player.transform.position;
            for (float end = Time.time + 0.6f; Time.time < end;) { Stick(Vector2.up); yield return null; }
            Stick(Vector2.zero);
            Vector3 moved = player.transform.position - start;
            moved.y = 0f;
            Vector3 up = Vector3.ProjectOnPlane(view.forward, Vector3.up);
            Assert.That(moved.magnitude, Is.GreaterThan(1.5f));
            Assert.That(Vector3.Angle(moved, up), Is.LessThan(3f));
            Assert.That(Quaternion.Angle(view.rotation, angle), Is.LessThan(0.01f));
        }

        [UnityTest]
        public IEnumerator StairsLeadOntoTheLedge()
        {
            Teleport(new Vector3(-5.5f, 1.1f, -1.4f), Quaternion.identity);
            foreach (Vector3 point in new[] { new Vector3(-7f, 0f, -1.4f), new Vector3(-8.84f, 0f, -2.16f), new Vector3(-9.6f, 0f, -4f), new Vector3(-10f, 0f, -7f) })
                yield return WalkTo(point, 4f);
            Assert.That(player.transform.position.y, Is.EqualTo(3f).Within(0.2f), "Player should stand on the 2 m ledge.");
        }

        [UnityTest]
        public IEnumerator PushingTheBlockOntoThePlateOpensTheDoor()
        {
            Component block = Single("Game.Puzzle.Pushable");
            Component plate = Single("Game.Puzzle.PressurePlate");
            Component gate = Single("Game.Puzzle.PuzzleGate");
            Component grabber = Single("Game.Puzzle.PushPullGrabber");
            yield return GrabBlock();

            Vector3 goal = plate.transform.position;
            for (float end = Time.time + 8f; Time.time < end && block.transform.position.x < goal.x;) { World(Vector3.right); yield return null; }
            for (float end = Time.time + 8f; Time.time < end && !(bool)Get(plate, "IsPressed");) { World(Vector3.forward); yield return null; }
            Stick(Vector2.zero);
            Assert.That(Get(plate, "IsPressed"), Is.True, $"Block stopped at {block.transform.position}.");
            Assert.That(Get(gate, "IsOpen"), Is.True);
            Assert.That(Get(grabber, "State").ToString(), Is.EqualTo("Gripping"), "Pressing the plate must not drop the block.");
            InputSystem.QueueStateEvent(pad, new GamepadState(GamepadButton.RightShoulder));
            yield return null;
            Stick(Vector2.zero);
            yield return new WaitForSeconds(2f);

            Teleport(new Vector3(-5f, 1.1f, 14.5f), Quaternion.identity);
            yield return WalkTo(new Vector3(-5f, 0f, 19.6f), 4f);
            Assert.That(player.transform.position.z, Is.GreaterThan(19f), "The open doorway should be walkable.");
        }

        [UnityTest]
        public IEnumerator ClosingTheSceneWhileHoldingTheBlockLogsNoError()
        {
            yield return GrabBlock();
            yield return CloseScene();
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator SceneryInFrontOfThePlayerFadesCompletely()
        {
            Teleport(new Vector3(16.5f, 1.1f, 7.5f), Quaternion.identity);
            Renderer tower = GameObject.Find("Tower").GetComponentInChildren<Renderer>();
            var block = new MaterialPropertyBlock();
            yield return new WaitForSeconds(3f);
            tower.GetPropertyBlock(block);
            Assert.That(block.HasFloat("_Fade"), Is.True, "The tower should be fading.");
            Assert.That(block.GetFloat("_Fade"), Is.EqualTo(0f));
        }

        [UnityTest]
        public IEnumerator PushingLeansSteadilyOnFastScreens()
        {
            yield return GrabBlock();
            Transform body = GameObject.Find("Jar Brain Visual").transform.Find("Body");
            Time.captureFramerate = 240;
            for (float end = Time.time + 1f; Time.time < end;) { World(Vector3.right); yield return null; }
            float least = float.MaxValue, most = 0f;
            for (float end = Time.time + 0.5f; Time.time < end;)
            {
                World(Vector3.right);
                yield return null;
                float lean = Vector3.Angle(body.up, Vector3.up);
                least = Mathf.Min(least, lean);
                most = Mathf.Max(most, lean);
            }
            Stick(Vector2.zero);
            Assert.That(least, Is.GreaterThan(4f));
            Assert.That(most - least, Is.LessThan(0.5f));
        }

        [UnityTest]
        public IEnumerator LoadingInsideTheBlockUsesTheRespawnPoint()
        {
            Component respawn = Single("Game.World.RespawnManager");
            MethodInfo restore = respawn.GetType().GetMethod("RestorePlayerPosition");
            Vector3 free = new Vector3(-5f, 1.1f, 0f);
            restore.Invoke(respawn, new object[] { free });
            Assert.That(Vector3.Distance(player.transform.position, free), Is.LessThan(0.1f), "A free position should be restored.");

            Vector3 inside = Single("Game.Puzzle.Pushable").transform.position + Vector3.up * 0.45f;
            restore.Invoke(respawn, new object[] { inside });
            yield return null;
            Vector3 point = GameObject.Find("Room Respawn Point").transform.position;
            Assert.That(Vector3.Distance(player.transform.position, point), Is.LessThan(0.3f));
        }

        IEnumerator GrabBlock()
        {
            Component block = Single("Game.Puzzle.Pushable");
            Teleport(block.transform.position + new Vector3(-1.5f, 0.45f, 0f), Quaternion.Euler(0f, 90f, 0f));
            yield return new WaitForSeconds(0.3f);
            InputSystem.QueueStateEvent(pad, new GamepadState(GamepadButton.RightShoulder));
            yield return null;
            Stick(Vector2.zero);
            yield return new WaitForSeconds(0.5f);
            Assert.That(Get(Single("Game.Puzzle.PushPullGrabber"), "State").ToString(), Is.EqualTo("Gripping"));
        }

        IEnumerator WalkTo(Vector3 point, float timeout)
        {
            for (float end = Time.time + timeout; Time.time < end;)
            {
                Vector3 toward = point - player.transform.position;
                toward.y = 0f;
                if (toward.magnitude < 0.3f) break;
                World(toward.normalized);
                yield return null;
            }
            Stick(Vector2.zero);
        }

        void World(Vector3 direction)
        {
            Vector3 local = Quaternion.Euler(0f, -Camera.main.transform.eulerAngles.y, 0f) * direction;
            Stick(new Vector2(local.x, local.z));
        }

        void Stick(Vector2 value) => InputSystem.QueueStateEvent(pad, new GamepadState { leftStick = value });

        void Teleport(Vector3 position, Quaternion rotation) =>
            player.GetType().GetMethod("Teleport").Invoke(player, new object[] { position, rotation });

        static void DisableSaving(Scene scene, LoadSceneMode mode) => ((Behaviour)Single("Game.Core.SaveCoordinator")).enabled = false;

        static Component Single(string type) =>
            (Component)UnityEngine.Object.FindObjectsByType(TypeOf(type), FindObjectsInactive.Include, FindObjectsSortMode.None)[0];

        static object Get(object target, string name) => target.GetType().GetProperty(name).GetValue(target);

        static void GameStateCall(string method) => TypeOf("Game.Core.GameState").GetMethod(method, BindingFlags.Static | BindingFlags.Public).Invoke(null, null);

        static Type TypeOf(string name)
        {
            foreach (Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                Type type = assembly.GetType(name, false);
                if (type != null) return type;
            }
            throw new TypeLoadException(name);
        }
    }
}
#endif
