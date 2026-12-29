using System;
using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Game.Interaction.PlayMode.Tests
{
    public class FixedFollowCameraTests
    {
        readonly System.Collections.Generic.List<UnityEngine.Object> cleanup = new System.Collections.Generic.List<UnityEngine.Object>();

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            foreach (var item in cleanup) if (item != null) UnityEngine.Object.Destroy(item);
            cleanup.Clear();
            yield return null;
        }

        [UnityTest]
        public IEnumerator CameraStopsBeforeWallAndKeepsPlayerInFrameDirection()
        {
            var target = new GameObject("Camera Target");
            cleanup.Add(target);
            target.transform.position = Vector3.zero;

            var wall = new GameObject("Camera Occluder");
            cleanup.Add(wall);
            wall.transform.position = new Vector3(0f, 4.5f, -4f);
            wall.transform.localScale = new Vector3(10f, 10f, 0.3f);
            wall.AddComponent<BoxCollider>();

            Type configType = TypeOf("Game.CameraRig.CameraRigConfig");
            var config = ScriptableObject.CreateInstance(configType);
            cleanup.Add(config);
            Set(config, "offset", new Vector3(0f, 10f, -7f));
            Set(config, "collisionRadius", 0.2f);
            Set(config, "collisionPadding", 0.15f);
            Set(config, "obstructionLayers", (LayerMask)(~0));

            var cameraObject = new GameObject("Test Follow Camera");
            cleanup.Add(cameraObject);
            cameraObject.SetActive(false);
            cameraObject.transform.position = new Vector3(0f, 10f, -7f);
            Component camera = cameraObject.AddComponent(TypeOf("Game.CameraRig.FixedFollowCamera"));
            Set(camera, "target", target.transform);
            Set(camera, "config", config);
            cameraObject.SetActive(true);

            yield return null;
            yield return null;

            Vector3 focus = target.transform.position + Vector3.up;
            Vector3 desired = target.transform.position + new Vector3(0f, 10f, -7f);
            Assert.That(Vector3.Distance(focus, cameraObject.transform.position), Is.LessThan(Vector3.Distance(focus, desired)));
            Assert.That(Physics.CheckSphere(cameraObject.transform.position, 0.19f), Is.False);
            Assert.That(Vector3.Angle(cameraObject.transform.forward, (focus - cameraObject.transform.position).normalized), Is.LessThan(0.1f));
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
    }
}
