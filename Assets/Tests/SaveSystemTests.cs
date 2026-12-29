using System;
using System.IO;
using System.Reflection;
using Game.Core;
using NUnit.Framework;

namespace Game.Parts.Tests
{
    public class SaveSystemTests
    {
        string directory;
        string path;

        [SetUp]
        public void SetUp()
        {
            directory = Path.Combine(Path.GetTempPath(), "OverGrowthSaveTests_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
            path = Path.Combine(directory, "save.json");
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(directory)) Directory.Delete(directory, true);
        }

        [Test]
        public void ReplacingSavePreservesThePreviousFileAsBackup()
        {
            SaveToFile(path, new SaveData { battery = 90f });
            SaveToFile(path, new SaveData { battery = 40f });

            Assert.That(TryLoadFromFile(path, out SaveData current), Is.True);
            Assert.That(current.battery, Is.EqualTo(40f));
            Assert.That(TryLoadFromFile(path + ".bak", out SaveData backup), Is.True);
            Assert.That(backup.battery, Is.EqualTo(90f));
        }

        static void SaveToFile(string file, SaveData data) =>
            typeof(SaveSystem).GetMethod("SaveToFile", BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, new object[] { file, data });

        static bool TryLoadFromFile(string file, out SaveData data)
        {
            object[] arguments = { file, null };
            bool succeeded = (bool)typeof(SaveSystem).GetMethod("TryLoadFromFile", BindingFlags.Static | BindingFlags.NonPublic)
                .Invoke(null, arguments);
            data = arguments[1] as SaveData;
            return succeeded;
        }
    }
}
