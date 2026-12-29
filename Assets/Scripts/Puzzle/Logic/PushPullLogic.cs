using System;
using System.Numerics;

namespace Game.Puzzle.Logic
{
    public enum PushableFace { PositiveX, NegativeX, PositiveZ, NegativeZ }

    public readonly struct PairPose
    {
        public readonly Vector3 playerPosition;
        public readonly Quaternion playerRotation;
        public readonly Vector3 objectPosition;
        public readonly Quaternion objectRotation;

        public PairPose(Vector3 playerPosition, Quaternion playerRotation, Vector3 objectPosition, Quaternion objectRotation)
        {
            this.playerPosition = playerPosition;
            this.playerRotation = playerRotation;
            this.objectPosition = objectPosition;
            this.objectRotation = objectRotation;
        }
    }

    public interface IPushPullSweep
    {
        float SweepObject(PairPose from, Vector3 delta);
        float SweepPlayer(PairPose from, Vector3 delta);
        bool HasGroundSupport(PairPose pose);
    }

    public static class PushPullLogic
    {
        public static PushableFace NearestFace(Vector3 playerLocalPosition, Vector3 halfExtents)
        {
            PushableFace bestFace = PushableFace.PositiveX;
            float bestDistance = float.PositiveInfinity;
            for (int i = 0; i < 4; i++)
            {
                PushableFace face = (PushableFace)i;
                Vector3 center = FaceCenter(face, halfExtents);
                float distance = Vector3.DistanceSquared(playerLocalPosition, center);
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    bestFace = face;
                }
            }
            return bestFace;
        }

        public static Vector3 FaceCenter(PushableFace face, Vector3 halfExtents) => face switch
        {
            PushableFace.PositiveX => new Vector3(halfExtents.X, 0f, 0f),
            PushableFace.NegativeX => new Vector3(-halfExtents.X, 0f, 0f),
            PushableFace.PositiveZ => new Vector3(0f, 0f, halfExtents.Z),
            _ => new Vector3(0f, 0f, -halfExtents.Z)
        };

        public static Vector3 FaceNormal(PushableFace face) => face switch
        {
            PushableFace.PositiveX => Vector3.UnitX,
            PushableFace.NegativeX => -Vector3.UnitX,
            PushableFace.PositiveZ => Vector3.UnitZ,
            _ => -Vector3.UnitZ
        };

        public static Vector3 SocketPosition(Vector3 objectPosition, Quaternion objectRotation, Vector3 halfExtents,
            PushableFace face, float playerY, float playerRadius, float gripDistance)
        {
            Vector3 local = FaceNormal(face) * SocketDistance(face, halfExtents, playerRadius, gripDistance);
            Vector3 world = objectPosition + Vector3.Transform(local, objectRotation);
            world.Y = playerY;
            return world;
        }

        public static float SocketDistance(PushableFace face, Vector3 halfExtents, float playerRadius, float gap) =>
            MathF.Abs(Vector3.Dot(FaceNormal(face), halfExtents)) + MathF.Max(0f, playerRadius) + MathF.Max(0f, gap);

        public static bool HasSocketClearance(Vector3 playerCenter, Vector3 blockFaceCenter, Vector3 faceNormal, float playerRadius)
        {
            if (faceNormal.LengthSquared() < 0.000001f) return false;
            return Vector3.Dot(playerCenter - blockFaceCenter, Vector3.Normalize(faceNormal)) >= MathF.Max(0f, playerRadius);
        }

        public static Vector3 ProjectAxisLockedInput(Vector3 input, Vector3 faceNormal, bool allowWorldX, bool allowWorldZ)
        {
            input.Y = 0f;
            faceNormal.Y = 0f;
            if (!allowWorldX) input.X = 0f;
            if (!allowWorldZ) input.Z = 0f;
            if (faceNormal.LengthSquared() < 0.000001f) return Vector3.Zero;
            faceNormal = Vector3.Normalize(faceNormal);
            return faceNormal * Vector3.Dot(input, faceNormal);
        }

        public static Vector3 ClampDeltaByLag(Vector3 currentLag, Vector3 requestedDelta, float maxLag)
        {
            maxLag = MathF.Max(0f, maxLag);
            Vector3 end = currentLag + requestedDelta;
            if (end.LengthSquared() <= maxLag * maxLag) return requestedDelta;

            float a = Vector3.Dot(requestedDelta, requestedDelta);
            if (a <= 0.0000001f) return Vector3.Zero;
            float b = 2f * Vector3.Dot(currentLag, requestedDelta);
            float c = Vector3.Dot(currentLag, currentLag) - maxLag * maxLag;
            float discriminant = b * b - 4f * a * c;
            if (discriminant < 0f) return Vector3.Zero;
            if (c > 0f && b >= 0f) return Vector3.Zero;
            float numerator = c <= 0f ? -b + MathF.Sqrt(discriminant) : -b - MathF.Sqrt(discriminant);
            float t = Math.Clamp(numerator / (2f * a), 0f, 1f);
            return requestedDelta * t;
        }

        public static Vector3 SnapToGrid(Vector3 position, float gridSize)
        {
            if (gridSize <= 0f) return position;
            return new Vector3(MathF.Round(position.X / gridSize) * gridSize, position.Y,
                MathF.Round(position.Z / gridSize) * gridSize);
        }

        public static Vector3 BlockTargetFromPlayer(PairPose pair, Vector3 worldOffset) => pair.playerPosition + worldOffset;

        public static PairPose ResolveRigidTranslation(PairPose pose, Vector3 requestedDelta, float skin,
            IPushPullSweep sweep, out bool blocked)
        {
            blocked = false;
            PairPose result = pose;
            result = ResolveAxis(result, new Vector3(requestedDelta.X, 0f, 0f), skin, sweep, ref blocked, out bool playerBlocked);
            if (playerBlocked) return pose;
            result = ResolveAxis(result, new Vector3(0f, 0f, requestedDelta.Z), skin, sweep, ref blocked, out playerBlocked);
            return playerBlocked ? pose : result;
        }

        static PairPose ResolveAxis(PairPose pose, Vector3 delta, float skin, IPushPullSweep sweep,
            ref bool blocked, out bool playerBlocked)
        {
            playerBlocked = false;
            float distance = delta.Length();
            if (distance <= 0f) return pose;
            if (sweep.SweepPlayer(pose, delta) < distance)
            {
                blocked = true;
                playerBlocked = true;
                return pose;
            }
            float safeDistance = MathF.Min(distance, sweep.SweepObject(pose, delta));
            if (safeDistance < distance)
            {
                safeDistance = MathF.Max(0f, safeDistance - skin);
                blocked = true;
            }
            return Translate(pose, delta * (safeDistance / distance));
        }

        public static PairPose Translate(PairPose pose, Vector3 delta) => new PairPose(
            pose.playerPosition + delta, pose.playerRotation,
            pose.objectPosition + delta, pose.objectRotation);

        public static PairPose ResolveTranslation(PairPose pose, Vector3 requestedDelta, float skin, IPushPullSweep sweep,
            out float appliedFraction)
        {
            float distance = requestedDelta.Length();
            if (distance <= 0f) { appliedFraction = 1f; return pose; }
            float safe = MathF.Min(distance, MathF.Min(sweep.SweepObject(pose, requestedDelta), sweep.SweepPlayer(pose, requestedDelta)));
            if (safe < distance) safe = MathF.Max(0f, safe - skin);
            appliedFraction = safe / distance;
            return Translate(pose, requestedDelta * appliedFraction);
        }

        public static bool ShouldStopAtGap(bool hasGroundSupport, bool stopAtGap) => !hasGroundSupport && stopAtGap;

        public static float Speed(float force, float mass, float minimumForceMassRatio, float baseSpeed, float multiplier)
        {
            if (mass <= 0f || force / mass < minimumForceMassRatio) return 0f;
            return baseSpeed * multiplier * Math.Clamp(force / mass, 0f, 1f);
        }

        public static float Approach(float current, float target, float acceleration, float deceleration, float deltaTime)
        {
            float rate = MathF.Abs(target) > MathF.Abs(current) ? acceleration : deceleration;
            return MoveTowards(current, target, MathF.Max(0f, rate * deltaTime));
        }

        public static Vector3 Approach(Vector3 current, Vector3 target, float acceleration, float deceleration, float deltaTime)
        {
            float rate = target.LengthSquared() > current.LengthSquared() ? acceleration : deceleration;
            float maxDelta = MathF.Max(0f, rate * deltaTime);
            Vector3 delta = target - current;
            float distance = delta.Length();
            return distance <= maxDelta || distance <= 0f ? target : current + delta * (maxDelta / distance);
        }

        static float MoveTowards(float current, float target, float maxDelta) =>
            MathF.Abs(target - current) <= maxDelta ? target : current + MathF.Sign(target - current) * maxDelta;
    }
}
