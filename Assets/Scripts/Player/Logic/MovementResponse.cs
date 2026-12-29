using System;

namespace Game.Player.Logic
{
    public readonly struct HorizontalSpeed
    {
        public readonly float X;
        public readonly float Y;

        public HorizontalSpeed(float x, float y)
        {
            X = x;
            Y = y;
        }
    }

    public static class MovementResponse
    {
        /// Turns screen-relative input into world X/Z for a camera with the given yaw.
        public static HorizontalSpeed RotateInput(float x, float y, float yawDegrees)
        {
            double radians = yawDegrees * Math.PI / 180d;
            double sin = Math.Sin(radians), cos = Math.Cos(radians);
            return new HorizontalSpeed((float)(x * cos + y * sin), (float)(y * cos - x * sin));
        }

        public static HorizontalSpeed NormalizeInput(float x, float y, float deadzone, float speed)
        {
            double magnitudeSquared = (double)x * x + (double)y * y;
            float threshold = Math.Max(0f, deadzone);
            if (magnitudeSquared <= (double)threshold * threshold || magnitudeSquared == 0d)
                return new HorizontalSpeed(0f, 0f);

            double magnitude = Math.Sqrt(magnitudeSquared);
            double targetSpeed = Math.Max(0f, speed) * Math.Min(1d, magnitude);
            return new HorizontalSpeed((float)(x / magnitude * targetSpeed), (float)(y / magnitude * targetSpeed));
        }

        public static HorizontalSpeed Approach(HorizontalSpeed current, HorizontalSpeed target,
            float acceleration, float deceleration, float deltaTime)
        {
            float dx = target.X - current.X;
            float dy = target.Y - current.Y;
            double distance = Math.Sqrt((double)dx * dx + (double)dy * dy);
            if (distance == 0d) return target;

            float currentMagnitudeSquared = current.X * current.X + current.Y * current.Y;
            float targetMagnitudeSquared = target.X * target.X + target.Y * target.Y;
            float directionDot = current.X * target.X + current.Y * target.Y;
            float rate = targetMagnitudeSquared < currentMagnitudeSquared || directionDot < 0f
                ? deceleration
                : acceleration;
            float step = Math.Max(0f, rate) * Math.Max(0f, deltaTime);
            if (distance <= step) return target;
            float scale = step / (float)distance;
            return new HorizontalSpeed(current.X + dx * scale, current.Y + dy * scale);
        }
    }
}
