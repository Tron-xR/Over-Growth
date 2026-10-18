using Game.Puzzle.Logic;
using NUnit.Framework;

namespace Game.Parts.Tests
{
    public class ObjectInteractionStateMachineTests
    {
        [Test]
        public void CarryAndGripAreMutuallyExclusiveAndReleaseToIdle()
        {
            var state = new ObjectInteractionStateMachine();
            Assert.That(state.State, Is.EqualTo(ObjectInteractionState.Idle));
            Assert.That(state.TryStart(ObjectInteractionState.Carrying), Is.True);
            Assert.That(state.TryStart(ObjectInteractionState.Gripping), Is.False);
            Assert.That(state.Release(ObjectInteractionState.Gripping), Is.False);
            Assert.That(state.Release(ObjectInteractionState.Carrying), Is.True);
            Assert.That(state.TryStart(ObjectInteractionState.Gripping), Is.True);
            Assert.That(state.Release(ObjectInteractionState.Gripping), Is.True);
        }
    }
}
