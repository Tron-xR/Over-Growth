#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Game.EditorTools
{
    public static class SaveMenu
    {
        [MenuItem("Game/Dev/Delete Save")]
        public static void DeleteSave()
        {
            string path = Path.Combine(Application.persistentDataPath, "save.json");
            bool deleted = false;
            foreach (string candidate in new[] { path, path + ".bak", path + ".tmp" })
            {
                if (!File.Exists(candidate)) continue;
                File.Delete(candidate);
                Debug.Log($"Deleted save file: {candidate}");
                deleted = true;
            }
            if (!deleted) Debug.Log($"No save file found at: {path}");
        }
    }
}
#endif
