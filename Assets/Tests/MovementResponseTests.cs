using Game.Player.Logic;
using NUnit.Framework;

namespace Game.Parts.Tests
{
    public class MovementResponseTests
    {
        [Test]
        public void InputBelowDeadzoneProducesNoMovement()
        {
            HorizontalSpeed target = MovementResponse.NormalizeInput(0.06f, 0.06f, 0.1f, 3f);

            Assert.That(target.X, Is.Zero);
            Assert.That(target.Y, Is.Zero);
        }

        [Test]
        public void DiagonalInputIsNormalizedToTargetSpeed()
        {
            HorizontalSpeed target = MovementResponse.NormalizeInput(1f, 1f, 0.1f, 3f);

            Assert.That(target.X * target.X + target.Y * target.Y, Is.EqualTo(9f).Within(0.0001f));
        }

        [Test]
        public void PartialStickTiltScalesSpeed()
        {
            HorizontalSpeed target = MovementResponse.NormalizeInput(0.5f, 0f, 0.1f, 3f);

            Assert.That(target.X, Is.EqualTo(1.5f).Within(0.0001f));
            Assert.That(target.Y, Is.Zero);
        }

        [Test]
        public void AccelerationApproachesTargetWithoutOvershooting()
        {
            HorizontalSpeed speed = MovementResponse.Approach(new HorizontalSpeed(0f, 0f),
                new HorizontalSpeed(3f, 0f), 100f, 160f, 0.01f);

            Assert.That(speed.X, Is.EqualTo(1f).Within(0.0001f));
            Assert.That(speed.Y, Is.Zero);
        }

        [Test]
        public void DecelerationStopsAtZeroWithoutReversing()
        {
            HorizontalSpeed speed = MovementResponse.Approach(new HorizontalSpeed(1f, 0f),
                new HorizontalSpeed(0f, 0f), 100f, 160f, 0.01f);

            Assert.That(speed.X, Is.Zero);
            Assert.That(speed.Y, Is.Zero);
        }

        [Test]
        public void ReversingDirectionUsesTheBrakingRateFirst()
        {
            HorizontalSpeed speed = MovementResponse.Approach(new HorizontalSpeed(1f, 0f),
                new HorizontalSpeed(-1f, 0f), 100f, 160f, 0.005f);

            Assert.That(speed.X, Is.EqualTo(0.2f).Within(0.0001f));
            Assert.That(speed.Y, Is.Zero);
        }
    }
}
