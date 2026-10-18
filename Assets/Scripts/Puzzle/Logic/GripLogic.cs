using System;
using System.Numerics;

namespace Game.Puzzle.Logic
{
    public enum GripFace { PositiveX, NegativeX, PositiveZ, NegativeZ }

    public readonly struct GripSweepHit
    {
        public readonly float Distance;
        public readonly string ColliderName;
        public readonly Vector3 Point;
        public readonly Vector3 Normal;
        public bool IsHit => !string.IsNullOrEmpty(ColliderName) && !float.IsNaN(Distance) && !float.IsInfinity(Distance);

        public GripSweepHit(float distance, string colliderName, Vector3 point, Vector3 normal)
        {
            Distance = distance;
            ColliderName = colliderName;
            Point = point;
            Normal = normal;
        }

        public static GripSweepHit None => new GripSweepHit(float.PositiveInfinity, null, Vector3.Zero, Vector3.Zero);
    }

    public readonly struct PairDeltaResolution
    {
        public readonly Vector2 Delta;
        public readonly GripSweepHit XHit;
        public readonly GripSweepHit ZHit;
        public PairDeltaResolution(Vector2 delta, GripSweepHit xHit, GripSweepHit zHit)
        { Delta = delta; XHit = xHit; ZHit = zHit; }
    }

    public interface IPairSweep
    {
        GripSweepHit SweepBlock(Vector2 origin, Vector2 delta);
        GripSweepHit SweepPlayer(Vector2 origin, Vector2 delta);
    }

    public static class GripLogic
    {
        public static bool IsBlockingNormal(Vector2 movement, Vector3 normal) =>
            movement.LengthSquared() > 0f && normal.X * movement.X + normal.Z * movement.Y < -0.001f;

        public static bool IsBelowSweep(float colliderTop, float sweepBottom) => colliderTop <= sweepBottom + 0.001f;

        public static GripFace NearestFace(Vector3 center, Vector3 halfExtents, Vector3 player)
        {
            float x = player.X - center.X;
            float z = player.Z - center.Z;
            float dx = Math.Max(0f, Math.Abs(z) - halfExtents.Z);
            float dz = Math.Max(0f, Math.Abs(x) - halfExtents.X);
            float px = Math.Abs(Math.Abs(x) - halfExtents.X);
            float pz = Math.Abs(Math.Abs(z) - halfExtents.Z);
            float xDistance = px * px + dx * dx;
            float zDistance = pz * pz + dz * dz;
            if (xDistance <= zDistance) return x < 0f ? GripFace.NegativeX : GripFace.PositiveX;
            return z < 0f ? GripFace.NegativeZ : GripFace.PositiveZ;
        }

        public static Vector3 Socket(Vector3 center, Vector3 halfExtents, GripFace face,
            float playerY, float playerRadius, float gap)
        {
            float clearance = Math.Max(0f, playerRadius) + Math.Max(0f, gap);
            switch (face)
            {
                case GripFace.PositiveX: return new Vector3(center.X + halfExtents.X + clearance, playerY, center.Z);
                case GripFace.NegativeX: return new Vector3(center.X - halfExtents.X - clearance, playerY, center.Z);
                case GripFace.PositiveZ: return new Vector3(center.X, playerY, center.Z + halfExtents.Z + clearance);
                default: return new Vector3(center.X, playerY, center.Z - halfExtents.Z - clearance);
            }
        }

        public static Vector2 SnapToGrid(Vector2 position, float gridSize)
        {
            if (!Finite(gridSize) || gridSize <= 0f) return position;
            return new Vector2((float)Math.Round(position.X / gridSize) * gridSize,
                (float)Math.Round(position.Y / gridSize) * gridSize);
        }

        public static float Speed(float force, float mass, float minimumForceMassRatio, float speedScale, float maxSpeed)
        {
            if (!Finite(force) || !Finite(mass) || mass <= 0f || force <= 0f) return 0f;
            float ratio = force / mass;
            return ratio < Math.Max(0f, minimumForceMassRatio) ? 0f : Math.Min(Math.Max(0f, maxSpeed), ratio * Math.Max(0f, speedScale));
        }

        public static float Acceleration(float force, float mass, float accelerationScale, float maxAcceleration)
        {
            if (!Finite(force) || !Finite(mass) || mass <= 0f || force <= 0f) return 0f;
            return Math.Min(Math.Max(0f, maxAcceleration), force / mass * Math.Max(0f, accelerationScale));
        }

        public static Vector2 DesiredVelocity(Vector2 input, float maxSpeed)
        {
            float lengthSquared = input.LengthSquared();
            if (lengthSquared <= 0f) return Vector2.Zero;
            Vector2 normalized = lengthSquared > 1f ? Vector2.Normalize(input) : input;
            return normalized * Math.Max(0f, maxSpeed);
        }

        public static Vector2 Approach(Vector2 current, Vector2 desired, float acceleration, float deltaTime)
        {
            Vector2 difference = desired - current;
            float distance = difference.Length();
            float step = Math.Max(0f, acceleration) * Math.Max(0f, deltaTime);
            return distance <= step || distance <= 0f ? desired : current + difference * (step / distance);
        }

        public static PairDeltaResolution ResolvePairDelta(Vector2 playerPosition, Vector2 blockPosition, Vector2 requested,
            float skin, IPairSweep sweep)
        {
            if (sweep == null) return new PairDeltaResolution(Vector2.Zero, GripSweepHit.None, GripSweepHit.None);
            float x = ResolveAxis(playerPosition, blockPosition, new Vector2(requested.X, 0f), Math.Max(0f, skin), sweep, out var xHit);
            Vector2 xDelta = new Vector2(x, 0f);
            float z = ResolveAxis(playerPosition + xDelta, blockPosition + xDelta,
                new Vector2(0f, requested.Y), Math.Max(0f, skin), sweep, out var zHit);
            return new PairDeltaResolution(new Vector2(x, z), xHit, zHit);
        }

        static float ResolveAxis(Vector2 player, Vector2 block, Vector2 requested, float skin, IPairSweep sweep,
            out GripSweepHit blockingHit)
        {
            blockingHit = GripSweepHit.None;
            float length = requested.Length();
            if (length <= 0f) return 0f;
            GripSweepHit blockHit = sweep.SweepBlock(block, requested);
            GripSweepHit playerHit = sweep.SweepPlayer(player, requested);
            blockingHit = EarlierHit(blockHit, playerHit);
            if (!blockingHit.IsHit || blockingHit.Distance > length)
            {
                blockingHit = GripSweepHit.None;
                return requested.X != 0f ? requested.X : requested.Y;
            }
            if (blockingHit.Distance < 0f) return 0f;
            float allowed = Math.Min(length, Math.Max(0f, blockingHit.Distance - skin));
            return requested.X != 0f ? Math.Sign(requested.X) * allowed : Math.Sign(requested.Y) * allowed;
        }

        static GripSweepHit EarlierHit(GripSweepHit a, GripSweepHit b)
        {
            if (!a.IsHit) return b;
            if (!b.IsHit) return a;
            return a.Distance <= b.Distance ? a : b;
        }

        static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
    }
}
