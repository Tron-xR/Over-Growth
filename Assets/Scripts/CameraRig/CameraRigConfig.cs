using UnityEngine;

namespace Game.CameraRig
{
    [CreateAssetMenu(menuName = "Game/Camera Rig Config", fileName = "CameraRigConfig")]
    public class CameraRigConfig : ScriptableObject
    {
        public Vector3 offset = new Vector3(0f, 10f, -7f);
        [Min(0f)] public float smoothTime = 0.15f;
        [Min(0.1f)] public float lookAtHeight = 1f;
        [Min(0.01f)] public float collisionRadius = 0.2f;
        [Min(0f)] public float collisionPadding = 0.15f;
        public LayerMask obstructionLayers = ~0;
    }
}
