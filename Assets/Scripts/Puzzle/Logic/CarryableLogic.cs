using System;

namespace Game.Puzzle.Logic
{
    public static class CarryableLogic
    {
        public static float GroundSnapY(float rootY, float colliderBottomOffset, float groundY, float clearance) =>
            IsFinite(rootY) && IsFinite(colliderBottomOffset) && IsFinite(groundY) && IsFinite(clearance)
                ? groundY + Math.Max(0f, clearance) - colliderBottomOffset
                : rootY;

        public static float CarrySpeedMultiplier(float mass) =>
            IsFinite(mass) && mass > 0f ? (float)(1d / Math.Sqrt(1d + mass)) : 1f;

        public static float ThrowSpeed(float force, float mass, float scale, float minSpeed, float maxSpeed)
        {
            if (!IsFinite(force) || !IsFinite(mass) || !IsFinite(scale) || force <= 0f || mass <= 0f) return 0f;
            float min = Math.Max(0f, minSpeed);
            float max = Math.Max(min, maxSpeed);
            return Math.Max(min, Math.Min(max, force / mass * Math.Max(0f, scale)));
        }

        public static bool TryChooseFreeSpot(int candidateCount, Func<int, bool> isFree, out int index)
        {
            if (candidateCount > 0 && isFree != null)
                for (int i = 0; i < candidateCount; i++)
                    if (isFree(i)) { index = i; return true; }
            index = -1;
            return false;
        }

        static bool IsFinite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
    }
}
