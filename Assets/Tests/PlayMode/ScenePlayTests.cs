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
    /// Loads a scene and plays it through a virtual gamepad. SaveCoordinator is disabled so real saves are never touched.
    public abstract class ScenePlayTests
    {
        protected abstract string ScenePath { get; }
        protected Gamepad pad;
        protected Component player;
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

        protected static IEnumerator CloseScene()
        {
            Scene empty = SceneManager.CreateScene("Empty " + Guid.NewGuid());
            Scene loaded = SceneManager.GetActiveScene();
            SceneManager.SetActiveScene(empty);
            yield return SceneManager.UnloadSceneAsync(loaded);
        }

        protected IEnumerator WalkTo(Vector3 point, float timeout)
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

        protected void World(Vector3 direction)
        {
            Vector3 local = Quaternion.Euler(0f, -Camera.main.transform.eulerAngles.y, 0f) * direction;
            Stick(new Vector2(local.x, local.z));
        }

        protected void Stick(Vector2 value) => InputSystem.QueueStateEvent(pad, new GamepadState { leftStick = value });

        protected void Teleport(Vector3 position, Quaternion rotation) =>
            player.GetType().GetMethod("Teleport").Invoke(player, new object[] { position, rotation });

        static void DisableSaving(Scene scene, LoadSceneMode mode) => ((Behaviour)Single("Game.Core.SaveCoordinator")).enabled = false;

        protected static Component Single(string type) =>
            (Component)UnityEngine.Object.FindObjectsByType(TypeOf(type), FindObjectsInactive.Include, FindObjectsSortMode.None)[0];

        protected static object Get(object target, string name) => target.GetType().GetProperty(name).GetValue(target);

        protected static void GameStateCall(string method) => TypeOf("Game.Core.GameState").GetMethod(method, BindingFlags.Static | BindingFlags.Public).Invoke(null, null);

        protected static Type TypeOf(string name)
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
