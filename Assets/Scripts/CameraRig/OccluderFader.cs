using System.Collections.Generic;
using UnityEngine;

namespace Game.CameraRig
{
    /// Dithers out scenery between the camera and the player. Needs materials with a _Fade property.
    /// Fades fully: leftover pixels near the camera would make depth of field blur the player.
    public class OccluderFader : MonoBehaviour
    {
        static readonly int FadeId = Shader.PropertyToID("_Fade");

        [SerializeField] Transform target;
        [SerializeField] CameraRigConfig config;
        [SerializeField, Min(0.1f)] float fadeSpeed = 5f;

        readonly RaycastHit[] hits = new RaycastHit[32];
        readonly HashSet<Collider> blocking = new HashSet<Collider>();
        readonly Dictionary<Collider, Renderer[]> renderers = new Dictionary<Collider, Renderer[]>();
        readonly Dictionary<Collider, float> fades = new Dictionary<Collider, float>();
        readonly List<Collider> active = new List<Collider>();
        MaterialPropertyBlock block;

        void Awake() => block = new MaterialPropertyBlock();

        void LateUpdate()
        {
            if (target == null || config == null) return;
            blocking.Clear();
            Vector3 origin = transform.position;
            Vector3 ray = target.position + Vector3.up * 0.3f - origin;
            // Stop short of the player so walls they lean on from the front stay solid.
            float distance = Mathf.Max(0f, ray.magnitude - 0.9f);
            int count = Physics.SphereCastNonAlloc(origin, 0.35f, ray.normalized, hits, distance,
                config.obstructionLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                Collider hit = hits[i].collider;
                if (hit.attachedRigidbody != null || hit.transform.IsChildOf(target)) continue;
                blocking.Add(hit);
                if (!fades.ContainsKey(hit)) fades[hit] = 1f;
                if (!renderers.ContainsKey(hit)) renderers[hit] = hit.GetComponentsInChildren<Renderer>();
            }

            active.Clear();
            active.AddRange(fades.Keys);
            foreach (Collider item in active)
            {
                if (item == null) { fades.Remove(item); renderers.Remove(item); continue; }
                float goal = blocking.Contains(item) ? 0f : 1f;
                float value = Mathf.MoveTowards(fades[item], goal, fadeSpeed * Time.deltaTime);
                fades[item] = value;
                Apply(renderers[item], value);
                if (value >= 1f) fades.Remove(item);
            }
        }

        void Apply(Renderer[] items, float value)
        {
            foreach (Renderer item in items)
            {
                if (item == null) continue;
                if (value >= 1f) { item.SetPropertyBlock(null); continue; }
                block.SetFloat(FadeId, value);
                item.SetPropertyBlock(block);
            }
        }
    }
}
