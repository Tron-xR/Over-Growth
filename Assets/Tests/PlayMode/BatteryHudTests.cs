using System;
using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Game.Interaction.PlayMode.Tests
{
    public class BatteryHudTests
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
        public IEnumerator BatteryHudPulsesLowAndShowsRefillFeedback()
        {
            Type configType = TypeOf("Game.Player.BatteryConfig");
            var config = ScriptableObject.CreateInstance(configType);
            cleanup.Add(config);

            var batteryObject = new GameObject("Test Battery");
            cleanup.Add(batteryObject);
            batteryObject.SetActive(false);
            Component battery = batteryObject.AddComponent(TypeOf("Game.Player.Battery"));
            Set(battery, "config", config);
            batteryObject.SetActive(true);

            var hudObject = new GameObject("Test Battery HUD");
            cleanup.Add(hudObject);
            hudObject.SetActive(false);
            Type imageType = TypeOf("UnityEngine.UI.Image");
            Component image = hudObject.AddComponent(imageType);
            Color normalColor = Get<Color>(image, "color");
            Component hud = hudObject.AddComponent(TypeOf("Game.UI.BatteryHud"));
            Set(hud, "battery", battery);
            Set(hud, "fill", image);
            hudObject.SetActive(true);

            Invoke(battery, "Spend", 90f);
            yield return null;
            yield return null;
            Assert.That(Get<float>(image, "fillAmount"), Is.EqualTo(0.1f).Within(0.001f));
            Assert.That(Get<Color>(image, "color"), Is.Not.EqualTo(normalColor));

            Invoke(battery, "Refill", float.MaxValue);
            Assert.That(Get<Color>(image, "color"), Is.EqualTo(new Color(0.4f, 1f, 0.75f, 1f)));
            Assert.That(Get<float>(image, "fillAmount"), Is.EqualTo(1f).Within(0.001f));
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
    }
}
