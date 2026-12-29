using UnityEngine;

namespace Game.World
{
    /// Noise-driven flicker for damaged lab lights.
    [RequireComponent(typeof(Light))]
    public class FlickerLight : MonoBehaviour
    {
        [SerializeField, Min(0f)] float speed = 7f;
        [SerializeField, Range(0f, 1f)] float minimum = 0.35f;
        Light source;
        float full, seed;

        void Awake()
        {
            source = GetComponent<Light>();
            full = source.intensity;
            seed = transform.position.x * 3.1f + transform.position.z * 7.7f;
        }

        void Update() => source.intensity = full * Mathf.Lerp(minimum, 1f, Mathf.PerlinNoise(Time.time * speed, seed));
    }
}
