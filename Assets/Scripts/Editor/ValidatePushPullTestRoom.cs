using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Game.Editor
{
    public static class ValidatePushPullTestRoom
    {
        const string ScenePath = "Assets/Scenes/PushPullTestRoom.unity";

        [MenuItem("Game/Dev/Validate Test Room")]
        static void Validate()
        {
            Scene scene = SceneManager.GetSceneByPath(ScenePath);
            bool opened = !scene.IsValid() || !scene.isLoaded;
            if (opened) scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
            Physics.SyncTransforms();
            int overlaps = 0;
            var roots = scene.GetRootGameObjects();
            var colliders = new System.Collections.Generic.List<Collider>();
            foreach (var root in roots)
                foreach (var collider in root.GetComponentsInChildren<Collider>())
                    if (collider.enabled && collider.gameObject.activeInHierarchy && !collider.isTrigger) colliders.Add(collider);

            for (int i = 0; i < colliders.Count; i++)
            for (int j = i + 1; j < colliders.Count; j++)
            {
                var a = colliders[i]; var b = colliders[j];
                if (!a.bounds.Intersects(b.bounds) || !Physics.ComputePenetration(a, a.transform.position, a.transform.rotation,
                        b, b.transform.position, b.transform.rotation, out _, out _)) continue;
                Debug.LogWarning($"Test room overlap: {a.name} <-> {b.name}", a);
                overlaps++;
            }
            Debug.Log(overlaps == 0 ? "Test room validation passed: no overlapping non-trigger colliders." :
                $"Test room validation found {overlaps} overlapping collider pair(s).");
            if (opened) EditorSceneManager.CloseScene(scene, true);
        }
    }
}
