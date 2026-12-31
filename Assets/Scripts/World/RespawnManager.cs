using System.Collections;
using System.Collections.Generic;
using System;
using UnityEngine;
using Game.Player;
using Game.World.Logic;

namespace Game.World
{
    public class RespawnManager : MonoBehaviour
    {
        const string ControlLock = "world.respawn";
        [SerializeField] Battery battery;
        [SerializeField] PlayerController player;
        [SerializeField] RespawnConfig config;
        [SerializeField] CanvasGroup fade;
        [SerializeField] string currentAreaId = "room";
        readonly Dictionary<string, RespawnPoint> points = new Dictionary<string, RespawnPoint>();
        Coroutine respawnRoutine;
        bool respawning;
        bool missingRespawnPointWarningLogged;
        Vector3 sceneStartPosition;
        Quaternion sceneStartRotation;
        readonly SafePositionTracker safePosition = new SafePositionTracker();
        public string CurrentAreaId => currentAreaId;
        public float KillY => config != null ? config.killY : float.NegativeInfinity;
        public event Action<string> OnAreaChanged;

        void Awake()
        {
            if (player != null)
            {
                sceneStartPosition = player.transform.position;
                sceneStartRotation = player.transform.rotation;
            }
            foreach (var p in FindObjectsOfType<RespawnPoint>()) points[p.areaId] = p;
            ResetSafePosition();
        }

        void OnEnable()
        {
            if (battery == null || player == null || config == null) { Debug.LogError("RespawnManager requires Battery, PlayerController, and RespawnConfig references.", this); enabled = false; return; }
            battery.OnDepleted += HandleDepleted;
        }
        void OnDisable()
        {
            if (battery != null) battery.OnDepleted -= HandleDepleted;
            if (respawnRoutine != null) StopCoroutine(respawnRoutine);
            player?.RemoveLock(ControlLock);
            if (fade != null)
            {
                fade.alpha = 0f;
                fade.blocksRaycasts = false;
            }
            respawnRoutine = null;
            respawning = false;
        }

        void Update()
        {
            var position = player.transform.position;
            safePosition.TryUpdate(position.x, position.y, position.z, player.IsGrounded, KillY);
            if (RespawnLogic.ShouldRespawn(position.y, KillY, respawning)) BeginRespawn(RespawnReason.KillPlane);
        }

        public bool SetCurrentArea(string areaId)
        {
            if (string.IsNullOrEmpty(areaId) || !points.ContainsKey(areaId)) return false;
            if (currentAreaId == areaId) return true;
            currentAreaId = areaId;
            missingRespawnPointWarningLogged = false;
            ResetSafePosition();
            OnAreaChanged?.Invoke(areaId);
            return true;
        }

        void ResetSafePosition()
        {
            if (points.TryGetValue(CurrentAreaId ?? "", out var point))
                safePosition.Reset(point.transform.position.x, point.transform.position.y, point.transform.position.z);
            else
                ResetSafePosition(sceneStartPosition);
        }

        void HandleDepleted() => BeginRespawn(RespawnReason.BatteryDepletion);

        void BeginRespawn(RespawnReason reason)
        {
            if (!RespawnLogic.CanBeginRespawn(respawning)) return;
            respawning = true;
            player.ReleaseGripForRespawn();
            Debug.Log($"Respawn started: {RespawnLogic.ReasonLabel(reason)}", this);
            respawnRoutine = StartCoroutine(Respawn(reason));
        }

        IEnumerator Respawn(RespawnReason reason)
        {
            player.AddLock(ControlLock);
            yield return FadeTo(1f);
            TeleportToCurrentRespawnPoint();
            if (reason == RespawnReason.BatteryDepletion) battery.Refill();
            yield return FadeTo(0f);
            player.RemoveLock(ControlLock);
            respawnRoutine = null;
            respawning = false;
        }

        public bool TryGetSafePosition(out Vector3 position)
        {
            if (safePosition.TryGet(out float x, out float y, out float z))
            {
                position = new Vector3(x, y, z);
                return true;
            }
            position = points.TryGetValue(CurrentAreaId ?? "", out var point) ? point.transform.position : sceneStartPosition;
            return false;
        }

        public RespawnPoint GetCurrentRespawnPoint()
        {
            if (points.TryGetValue(CurrentAreaId ?? "", out var point)) return point;
            throw new InvalidOperationException($"No RespawnPoint registered for area '{CurrentAreaId}'.");
        }

        public void TeleportToCurrentRespawnPoint()
        {
            if (points.TryGetValue(CurrentAreaId ?? "", out var point))
            {
                player.Teleport(point.transform.position, point.transform.rotation);
                ResetSafePosition(point.transform.position);
                return;
            }

            if (!missingRespawnPointWarningLogged)
            {
                Debug.LogWarning($"No RespawnPoint is registered for area '{CurrentAreaId}'; using the scene start position.", this);
                missingRespawnPointWarningLogged = true;
            }
            player.Teleport(sceneStartPosition, sceneStartRotation);
            ResetSafePosition(sceneStartPosition);
        }

        public void RestorePlayerPosition(Vector3 position)
        {
            if (OverlapsMovableObject(position))
            {
                TeleportToCurrentRespawnPoint();
                return;
            }
            player.Teleport(position, player.transform.rotation);
            ResetSafePosition(position);
        }

        /// Movable objects are not saved, so on load one may be back where the player stood.
        /// Static scenery is ignored: saved doors open only after the player is restored.
        bool OverlapsMovableObject(Vector3 position)
        {
            CharacterController body = player.CharacterController;
            float radius = player.CharacterRadius * 0.95f; // Touching is not overlapping.
            Vector3 center = position + player.transform.TransformVector(body.center);
            Vector3 half = Vector3.up * Mathf.Max(0f, body.height * 0.5f * player.transform.lossyScale.y - player.CharacterRadius);
            foreach (Collider hit in Physics.OverlapCapsule(center - half, center + half, radius, Physics.AllLayers, QueryTriggerInteraction.Ignore))
                if (hit.attachedRigidbody != null && !hit.transform.IsChildOf(player.transform)) return true;
            return false;
        }

        void ResetSafePosition(Vector3 position) => safePosition.Reset(position.x, position.y, position.z);

        System.Collections.IEnumerator FadeTo(float target)
        {
            float fadeSeconds = config.fadeSeconds;
            if (fade == null) { yield return new WaitForSecondsRealtime(fadeSeconds); yield break; }
            fade.blocksRaycasts = true;
            float start = fade.alpha;
            float startedAt = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - startedAt < fadeSeconds)
            {
                fade.alpha = Mathf.Lerp(start, target, (Time.realtimeSinceStartup - startedAt) / fadeSeconds);
                yield return null;
            }
            fade.alpha = target;
            fade.blocksRaycasts = target > 0f;
        }
    }
}
