using Game.Puzzle.Logic;
using NUnit.Framework;

namespace Game.Puzzle.Tests
{
    public class CarryableLogicTests
    {
        [Test]
        public void GroundSnapUsesColliderBottomAndClearance()
        {
            Assert.That(CarryableLogic.GroundSnapY(3f, -0.5f, 0f, 0.03f), Is.EqualTo(0.53f).Within(0.0001f));
        }

        [Test]
        public void CarryingMoreMassReducesSpeed()
        {
            Assert.That(CarryableLogic.CarrySpeedMultiplier(2f), Is.LessThan(CarryableLogic.CarrySpeedMultiplier(0.5f)));
            Assert.That(CarryableLogic.CarrySpeedMultiplier(0f), Is.EqualTo(1f));
        }

        [Test]
        public void FreeSpotChoiceReturnsFirstAvailableCandidate()
        {
            Assert.That(CarryableLogic.TryChooseFreeSpot(4, index => index >= 2, out int chosen), Is.True);
            Assert.That(chosen, Is.EqualTo(2));
        }

        [Test]
        public void FreeSpotChoiceFailsWhenEveryCandidateIsBlocked()
        {
            Assert.That(CarryableLogic.TryChooseFreeSpot(2, _ => false, out _), Is.False);
        }

        [Test]
        public void ThrowSpeedIsForceMassScaledAndClamped()
        {
            Assert.That(CarryableLogic.ThrowSpeed(2f, 1f, 5f, 2f, 4f), Is.EqualTo(4f).Within(0.0001f));
            Assert.That(CarryableLogic.ThrowSpeed(0.5f, 1f, 1f, 2f, 4f), Is.EqualTo(2f).Within(0.0001f));
            Assert.That(CarryableLogic.ThrowSpeed(0f, 1f, 1f, 2f, 4f), Is.Zero);
        }
    }
}
