using System;
using System.Numerics;

namespace Game.Puzzle.Logic
{
    public static class PhysicsGripLogic
    {
        public static Vector3 Target(Vector3 playerPosition, Vector3 socketOffset) => playerPosition + socketOffset;
        public static Vector3 Error(Vector3 target, Vector3 blockPosition) => target - blockPosition;

        public static Vector3 TargetVelocity(Vector3 error, float fixedDeltaTime, float gain, float maxSpeed)
        {
            if (fixedDeltaTime <= 0f) return Vector3.Zero;
            Vector3 velocity = error * (Math.Max(0f, gain) / fixedDeltaTime);
            float length = velocity.Length();
            float limit = Math.Max(0f, maxSpeed);
            return length > limit && length > 0f ? velocity * (limit / length) : velocity;
        }

        public static Vector3 ApproachVelocity(Vector3 current, Vector3 target, float acceleration, float deltaTime)
        {
            Vector3 difference = target - current;
            float distance = difference.Length();
            float step = Math.Max(0f, acceleration) * Math.Max(0f, deltaTime);
            return distance <= step || distance <= 0f ? target : current + difference * (step / distance);
        }

        public static Vector3 LimitPlayerDelta(Vector3 targetError, Vector3 requestedDelta, float maxLag)
        {
            targetError.Y = 0f;
            requestedDelta.Y = 0f;
            float radius = Math.Max(0f, maxLag);
            float radiusSquared = radius * radius;
            if (requestedDelta.LengthSquared() <= 0f ||
                (targetError + requestedDelta).LengthSquared() <= radiusSquared) return requestedDelta;

            float a = requestedDelta.LengthSquared();
            float b = 2f * Vector3.Dot(targetError, requestedDelta);
            float c = targetError.LengthSquared() - radiusSquared;
            float discriminant = b * b - 4f * a * c;
            if (discriminant < 0f) return Vector3.Zero;
            float root = (float)Math.Sqrt(discriminant);
            float t = c > 0f ? (-b - root) / (2f * a) : (-b + root) / (2f * a);
            return requestedDelta * Math.Min(1f, Math.Max(0f, t));
        }
    }
}
