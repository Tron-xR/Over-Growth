using Game.Puzzle.Logic;
using NUnit.Framework;

namespace Game.Puzzle.Tests
{
    public class InteractionSelectionLogicTests
    {
        [TestCase(1f, 0, 9, 1f, 1, 1, true)]
        [TestCase(1f, 1, 9, 1f, 0, 99, false)]
        [TestCase(1f, 1, 7, 1f, 1, 9, true)]
        [TestCase(1f, 1, 9, 1f, 1, 7, false)]
        [TestCase(0.5f, 2, 99, 1f, 0, 1, true)]
        public void CandidatesOrderByDistanceThenPriorityThenInstanceId(float distance, int priority, int id,
            float bestDistance, int bestPriority, int bestId, bool expected)
        {
            Assert.That(InteractionSelectionLogic.IsBetterCandidate(distance, priority, id,
                bestDistance, bestPriority, bestId), Is.EqualTo(expected));
        }
    }
}
