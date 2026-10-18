using Game.Puzzle.Logic;
using NUnit.Framework;
using UnityEngine;

namespace Game.Parts.Tests
{
    public class PushPullLogicTests
    {
        [TestCase(0.5f, 1f, 0f)]
        [TestCase(1f, 1f, 1f)]
        [TestCase(2f, 1f, 2f)]
        [TestCase(1f, 0f, 0f)]
        public void PushSpeedUsesForceAndMass(float force, float mass, float expected)
        {
            Assert.That(PushPullLogic.PushSpeed(force, mass), Is.EqualTo(expected));
        }

        [Test]
        public void GroundSnapPlacesColliderBottomAboveGround()
        {
            Assert.That(PushPullLogic.GroundSnapY(3f, -0.5f, 0f, 0.03f), Is.EqualTo(0.53f).Within(0.0001f));
        }

        [Test]
        public void CarryingMoreMassReducesSpeed()
        {
            Assert.That(PushPullLogic.CarrySpeedMultiplier(2f), Is.LessThan(PushPullLogic.CarrySpeedMultiplier(0.5f)));
            Assert.That(PushPullLogic.CarrySpeedMultiplier(0f), Is.EqualTo(1f));
        }

        [Test]
        public void FreeSpotChoiceReturnsNearestAvailableCandidate()
        {
            bool found = PushPullLogic.TryChooseFreeSpot(3, index => index == 2, out int chosen);
            Assert.That(found, Is.True);
            Assert.That(chosen, Is.EqualTo(2));
        }

        [Test]
        public void FreeSpotChoiceFailsWhenAllCandidatesAreBlocked()
        {
            Assert.That(PushPullLogic.TryChooseFreeSpot(1, _ => false, out _), Is.False);
        }

        [Test]
        public void InteractionStateAllowsOneHeldTypeAndReturnsToIdleOnRelease()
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

        [TestCase(2f, 0f, 1f, 0f)]
        [TestCase(0f, -2f, 0f, -1f)]
        [TestCase(2f, 2f, 1f, 0f)]
        public void GripFaceSelectionChoosesNearestSideAndBreaksDiagonalTiesByX(float px, float pz, float x, float z)
        {
            var face = PushPullLogic.ChooseGripFace(px, pz);
            float faceX = face == GripFace.PositiveX ? 1f : face == GripFace.NegativeX ? -1f : 0f;
            float faceZ = face == GripFace.PositiveZ ? 1f : face == GripFace.NegativeZ ? -1f : 0f;
            Assert.That(faceX, Is.EqualTo(x));
            Assert.That(faceZ, Is.EqualTo(z));
        }

        [Test]
        public void GripInputProjectsToOneAxis()
        {
            Assert.That(PushPullLogic.ProjectGripInput(0.6f, 0.8f, 1f, 0f), Is.EqualTo(0.6f).Within(0.0001f));
            Assert.That(PushPullLogic.ProjectGripInput(0.6f, 0.8f, 0f, -1f), Is.EqualTo(-0.8f).Within(0.0001f));
        }

        [Test]
        public void GripMovementCanBeFreeOrProjectedToGripAxis()
        {
            var free = PushPullLogic.ProjectMovement(0.6f, 0.8f, 1f, 0f, false);
            var locked = PushPullLogic.ProjectMovement(0.6f, 0.8f, 1f, 0f, true);
            Assert.That(free.X, Is.EqualTo(0.6f).Within(0.0001f));
            Assert.That(free.Z, Is.EqualTo(0.8f).Within(0.0001f));
            Assert.That(locked.X, Is.EqualTo(0.6f).Within(0.0001f));
            Assert.That(locked.Z, Is.Zero);
        }

        [Test]
        public void GripDeltaSlidesAlongUnblockedAxisAndStopsWhenBothAxesBlocked()
        {
            var slide = PushPullLogic.ResolveDeltaPerAxis(1f, 2f, (x, z) => z > 0f);
            var blocked = PushPullLogic.ResolveDeltaPerAxis(1f, 2f, (x, z) => x > 0f);
            Assert.That(slide.X, Is.EqualTo(1f));
            Assert.That(slide.Z, Is.Zero);
            Assert.That(blocked.X, Is.Zero);
            Assert.That(blocked.Z, Is.EqualTo(2f));
        }

        [TestCase(GripFace.PositiveX, 1.55f, 0f)]
        [TestCase(GripFace.NegativeZ, 0f, -2.55f)]
        public void GripSocketOffsetUsesChosenFace(GripFace face, float expectedX, float expectedZ)
        {
            PushPullLogic.GripSocketOffset(face, 1f, 2f, 0.5f, 0.05f, out float x, out float z);
            Assert.That(x, Is.EqualTo(expectedX).Within(0.0001f));
            Assert.That(z, Is.EqualTo(expectedZ).Within(0.0001f));
        }

        [Test]
        public void GripOffsetKeepsTheBlockAtTheSameRelativePosition()
        {
            Vector3 player = new Vector3(1f, 2f, 3f);
            Vector3 block = new Vector3(1.5f, 2f, 2f);
            Vector3 offset = PushPullLogic.GripOffset(player, block);
            Assert.That(PushPullLogic.GripBlockPosition(new Vector3(4f, 2f, 5f), offset), Is.EqualTo(new Vector3(4.5f, 2f, 4f)));
        }

        [Test]
        public void GripVelocityBuildsAndReleasesInsteadOfChangingInstantly()
        {
            Vector3 moving = PushPullLogic.ApproachGripVelocity(Vector3.zero, Vector3.forward * 2f, 8f, 0.1f);
            Vector3 slowing = PushPullLogic.ApproachGripVelocity(moving, Vector3.zero, 12f, 0.1f);
            Assert.That(moving.magnitude, Is.EqualTo(0.8f).Within(0.0001f));
            Assert.That(slowing.magnitude, Is.EqualTo(0f).Within(0.0001f));
        }

        [Test]
        public void GripOffsetKeepsTheSocketFixedWhileThePairMovesDiagonally()
        {
            Vector3 offset = new Vector3(0.7f, 0.5f, -0.8f);
            Quaternion gripFacing = Quaternion.Euler(0f, 35f, 0f);
            Vector3 player = new Vector3(2f, 1f, 3f);
            Vector3 block = PushPullLogic.GripBlockPosition(player, gripFacing, offset);
            Vector3 movedPlayer = player + new Vector3(1f, 0f, 1f);
            Vector3 movedBlock = PushPullLogic.GripBlockPosition(movedPlayer, gripFacing, offset);
            Assert.That(movedBlock - movedPlayer, Is.EqualTo(block - player));
        }

        [Test]
        public void LocalGripSocketUsesBlockOrientation()
        {
            Vector3 localSocket = new Vector3(0f, 0.5f, -0.75f);
            Quaternion rotation = Quaternion.Euler(0f, 90f, 0f);
            Vector3 player = new Vector3(3f, 1f, 2f);
            Vector3 block = PushPullLogic.GripBlockPosition(player, rotation, localSocket);
            Assert.That(Vector3.Distance(Quaternion.Inverse(rotation) * (player - block), localSocket), Is.LessThan(0.0001f));
        }

        [Test]
        public void GripDeltaResolutionTestsEachAxisAndSlidesAlongTheFreeAxis()
        {
            var xBlocked = PushPullLogic.ResolveDeltaPerAxis(1f, 2f, (x, z) => x > 0f);
            Assert.That(xBlocked.X, Is.Zero);
            Assert.That(xBlocked.Z, Is.EqualTo(2f));

            var zBlocked = PushPullLogic.ResolveDeltaPerAxis(1f, 2f, (x, z) => z > 0f);
            Assert.That(zBlocked.X, Is.EqualTo(1f));
            Assert.That(zBlocked.Z, Is.Zero);

            var corner = PushPullLogic.ResolveDeltaPerAxis(1f, 2f, (x, z) => x > 0f || z > 0f);
            Assert.That(corner.X, Is.Zero);
            Assert.That(corner.Z, Is.Zero);
        }

        [TestCase(1, 0, 7, 1, 1, 99, true)]
        [TestCase(1, 1, 7, 1, 0, 1, false)]
        [TestCase(1, 3, 4, 1, 3, 5, true)]
        [TestCase(1, 3, 9, 1, 3, 5, false)]
        [TestCase(0.5f, 2, 99, 1, 0, 1, true)]
        public void CandidateTieBreakUsesBlockPriorityThenInstanceId(float distance, int priority, int id,
            float bestDistance, int bestPriority, int bestId, bool expected)
        {
            Assert.That(PushPullLogic.IsBetterCandidate(distance, priority, id,
                bestDistance, bestPriority, bestId), Is.EqualTo(expected));
        }

        [Test]
        public void ThrowVelocityIsDerivedClampedAndIncludesArc()
        {
            Assert.That(PushPullLogic.ThrowSpeed(2f, 1f, 5f, 2f, 4f), Is.EqualTo(4f).Within(0.0001f));
            Assert.That(PushPullLogic.ThrowSpeed(0.5f, 1f, 1f, 2f, 4f), Is.EqualTo(2f).Within(0.0001f));
            Assert.That(PushPullLogic.ThrowSpeed(0f, 1f, 1f, 2f, 4f), Is.EqualTo(0f));
        }
    }
}
