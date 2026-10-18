using System;
using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Game.Interaction.PlayMode.Tests
{
    public class PuzzleGateTests
    {
        readonly System.Collections.Generic.List<UnityEngine.Object> cleanup = new System.Collections.Generic.List<UnityEngine.Object>();

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            foreach (var item in cleanup) if (item != null) UnityEngine.Object.Destroy(item);
            cleanup.Clear();
            InvokeStatic(TypeOf("Game.Core.GameState"), "Clear");
            yield return null;
        }

        [UnityTest]
        public IEnumerator OpenGatePersistsAndRestoresItsBlockerAndVisual()
        {
            InvokeStatic(TypeOf("Game.Core.GameState"), "Set", "item.mobility_device");
            InvokeStatic(TypeOf("Game.Core.GameState"), "Set", "item.access_card");
            var first = CreateGate();
            yield return null;
            Invoke(first.Gate, "Interact");

            Assert.That(Get<bool>(first.Gate, "IsOpen"), Is.True);
            Assert.That(first.Blocker.enabled, Is.False);
            Assert.That(first.ClosedVisual.activeSelf, Is.False);
            Assert.That(InvokeStatic<bool>(TypeOf("Game.Core.GameState"), "Has", "door.room_exit"), Is.True);

            var restored = CreateGate();
            yield return null;
            yield return null;

            Assert.That(Get<bool>(restored.Gate, "IsOpen"), Is.True);
            Assert.That(restored.Blocker.enabled, Is.False);
            Assert.That(restored.ClosedVisual.activeSelf, Is.False);
        }

        (Component Gate, BoxCollider Blocker, GameObject ClosedVisual) CreateGate()
        {
            var blockerObject = new GameObject("Gate Blocker");
            cleanup.Add(blockerObject);
            var blocker = blockerObject.AddComponent<BoxCollider>();

            var closedVisual = new GameObject("Closed Gate Visual");
            cleanup.Add(closedVisual);

            var gateObject = new GameObject("Test Gate");
            cleanup.Add(gateObject);
            gateObject.SetActive(false);
            Component gate = gateObject.AddComponent(TypeOf("Game.Puzzle.PuzzleGate"));
            Set(gate, "requiredFlags", new[] { "item.mobility_device", "item.access_card" });
            Set(gate, "flagOnOpen", "door.room_exit");
            Set(gate, "closedVisual", closedVisual);
            Set(gate, "blocker", blocker);
            gateObject.SetActive(true);
            return (gate, blocker, closedVisual);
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

        static void Invoke(object target, string name, params object[] args) =>
            target.GetType().GetMethod(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).Invoke(target, args);

        static void InvokeStatic(Type type, string name, params object[] args) =>
            type.GetMethod(name, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic).Invoke(null, args);

        static T InvokeStatic<T>(Type type, string name, params object[] args) =>
            (T)type.GetMethod(name, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic).Invoke(null, args);
    }
}
