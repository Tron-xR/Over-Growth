using System;
using System.IO;
using UnityEngine;

namespace Game.Core
{
    public static class SaveSystem
    {
        static string Path => System.IO.Path.Combine(Application.persistentDataPath, "save.json");
        static string BackupPath(string path) => path + ".bak";

        public static void Save(SaveData data) => SaveToFile(Path, data);

        internal static void SaveToFile(string path, SaveData data)
        {
            string directory = System.IO.Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(directory)) Directory.CreateDirectory(directory);

            string temporary = path + ".tmp";
            File.WriteAllText(temporary, JsonUtility.ToJson(data, true));
            try
            {
                if (File.Exists(path)) File.Replace(temporary, path, BackupPath(path), true);
                else File.Move(temporary, path);
            }
            finally
            {
                if (File.Exists(temporary)) File.Delete(temporary);
            }
        }

        public static bool TryLoad(out SaveData data)
            => TryLoadFromFile(Path, out data);

        internal static bool TryLoadFromFile(string path, out SaveData data)
        {
            data = null;
            if (TryRead(path, out data)) return true;
            string backup = BackupPath(path);
            if (!File.Exists(backup)) return false;

            if (TryRead(backup, out data))
            {
                Debug.LogWarning($"Could not read save file '{path}'; loaded backup '{backup}'.");
                return true;
            }
            return false;
        }

        static bool TryRead(string path, out SaveData data)
        {
            data = null;
            if (!File.Exists(path)) return false;
            try
            {
                data = JsonUtility.FromJson<SaveData>(File.ReadAllText(path));
                return data != null;
            }
            catch (Exception e)
            {
                Debug.LogError($"Could not load save data from '{path}': {e.Message}");
                return false;
            }
        }
    }
}
