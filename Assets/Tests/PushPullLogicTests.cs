using Game.Puzzle;
using Game.Puzzle.Logic;
using NUnit.Framework;
using NQuaternion = System.Numerics.Quaternion;
using NVector3 = System.Numerics.Vector3;

namespace Game.Tests
{
    public class PushPullLogicTests
    {
        [Test]
        public void NearestFaceUsesTheRotatedObjectsLocalAxes()
        {
            NQuaternion objectRotation = NQuaternion.CreateFromAxisAngle(NVector3.UnitY, 1.5707963f);
            NVector3 playerWorld = NVector3.Transform(new NVector3(2f, 0f, 0.1f), objectRotation);
            NVector3 playerLocal = NVector3.Transform(playerWorld, NQuaternion.Inverse(objectRotation));

            Assert.That(PushPullLogic.NearestFace(playerLocal, new NVector3(0.5f, 0.5f, 0.5f)), Is.EqualTo(PushableFace.PositiveX));
        }

        [Test]
        public void RelativePoseRemainsConstantThroughFullTurnAroundPlayerPivot()
        {
            PairPose pose = new PairPose(new NVector3(0f, 0f, 0f), NQuaternion.Identity,
                new NVector3(0f, 0f, 1.2f), NQuaternion.Identity);
            NVector3 offset = PushPullLogic.RelativePosition(pose.playerPosition, pose.objectPosition, pose.objectRotation);

            for (int i = 0; i < 360; i++)
                pose = PushPullLogic.Rotate(pose, pose.playerPosition, 1f);

            NVector3 finalOffset = PushPullLogic.RelativePosition(pose.playerPosition, pose.objectPosition, pose.objectRotation);
            Assert.That(NVector3.Distance(finalOffset, offset), Is.LessThan(0.0001f));
            Assert.That(NVector3.Distance(pose.playerPosition, NVector3.Zero), Is.LessThan(0.0001f));
        }

        [TestCase(1f)]
        [TestCase(-1f)]
        public void BlockedPushAndPullStopTheWholePair(float direction)
        {
            var sweep = new FakeSweep { objectDistance = 0.25f, playerDistance = 0.7f };
            PairPose start = IdentityPair();
            PairPose result = PushPullLogic.ResolveTranslation(start, new NVector3(direction, 0f, 0f), 0.02f, sweep, out float fraction);

            Assert.That(fraction, Is.EqualTo(0.23f).Within(0.0001f));
            Assert.That(result.playerPosition.X, Is.EqualTo(result.objectPosition.X).Within(0.0001f));
        }

        [Test]
        public void BlockedPlayerCapsuleStopsTheBlockToo()
        {
            var sweep = new FakeSweep { objectDistance = 0.8f, playerDistance = 0.15f };
            PairPose result = PushPullLogic.ResolveTranslation(IdentityPair(), NVector3.UnitZ, 0.01f, sweep, out float fraction);

            Assert.That(fraction, Is.EqualTo(0.14f).Within(0.0001f));
            Assert.That(result.playerPosition.Z, Is.EqualTo(result.objectPosition.Z).Within(0.0001f));
        }

        [Test]
        public void BlockedRotationDoesNotChangeEitherPose()
        {
            var sweep = new FakeSweep { rotationClear = false };
            PairPose start = new PairPose(NVector3.Zero, NQuaternion.Identity, NVector3.UnitZ, NQuaternion.Identity);

            bool canRotate = PushPullLogic.TryRotate(start, NVector3.Zero, 45f, 5f, sweep, out PairPose candidate);

            Assert.That(canRotate, Is.False);
            Assert.That(candidate.objectPosition, Is.EqualTo(start.objectPosition));
            Assert.That(candidate.objectRotation, Is.EqualTo(start.objectRotation));
        }

        [Test]
        public void GapBehaviorEitherStopsOrAllowsThePair()
        {
            Assert.That(PushPullLogic.ShouldStopAtGap(false, true), Is.True);
            Assert.That(PushPullLogic.ShouldStopAtGap(false, false), Is.False);
            Assert.That(PushPullLogic.ShouldStopAtGap(true, true), Is.False);
        }

        [Test]
        public void HeavyObjectsMoveAndTurnMoreSlowlyAndTooHeavyForceIsRejected()
        {
            float lightSpeed = PushPullLogic.Speed(1f, 0.8f, 0.35f, 2.4f, 1f);
            float heavySpeed = PushPullLogic.Speed(1.2f, 3.2f, 0.35f, 2.4f, 0.6f);
            float heavyTurn = PushPullLogic.TurnRate(1.2f, 3.2f, 0.35f, 110f, 0.5f);

            Assert.That(lightSpeed, Is.GreaterThan(0f));
            Assert.That(heavySpeed, Is.LessThan(lightSpeed));
            Assert.That(heavyTurn, Is.LessThan(110f));
            Assert.That(PushPullLogic.Speed(1f, 3.2f, 0.35f, 2.4f, 0.6f), Is.Zero);
        }

        [Test]
        public void GrabStateRequiresSnapThenReleasesBackToIdle()
        {
            var state = new PushPullStateMachine();
            Assert.That(state.State, Is.EqualTo(PushPullState.Idle));
            Assert.That(state.BeginSnap(), Is.True);
            Assert.That(state.FinishSnap(true), Is.True);
            Assert.That(state.State, Is.EqualTo(PushPullState.Gripping));
            Assert.That(state.BeginRelease(), Is.True);
            Assert.That(state.FinishRelease(), Is.True);
            Assert.That(state.State, Is.EqualTo(PushPullState.Idle));
        }

        [Test]
        public void AccelerationAndDecelerationRampTheMovementSpeed()
        {
            float first = PushPullLogic.Approach(0f, 2f, 2f, 5f, 0.1f);
            float second = PushPullLogic.Approach(first, 2f, 2f, 5f, 0.1f);
            float slowing = PushPullLogic.Approach(second, 0f, 2f, 5f, 0.1f);

            Assert.That(first, Is.EqualTo(0.2f).Within(0.0001f));
            Assert.That(second, Is.GreaterThan(first));
            Assert.That(slowing, Is.LessThan(second));
        }

        [TestCase(PushableFace.PositiveX)]
        [TestCase(PushableFace.NegativeX)]
        [TestCase(PushableFace.PositiveZ)]
        [TestCase(PushableFace.NegativeZ)]
        public void SocketUsesRadiusAndGapOnEveryFaceWithoutOverlap(PushableFace face)
        {
            const float radius = 0.5f;
            const float gap = 0.2f;
            NVector3 half = new NVector3(0.5f, 0.5f, 0.5f);
            NVector3 point = PushPullLogic.SocketPosition(NVector3.Zero, NQuaternion.Identity, half, face, 0f, radius, gap);
            NVector3 normal = PushPullLogic.FaceNormal(face);
            float faceCoordinate = NVector3.Dot(PushPullLogic.FaceCenter(face, half), normal);
            float capsuleSurface = NVector3.Dot(point, normal) - radius;

            Assert.That(PushPullLogic.SocketDistance(face, half, radius, gap), Is.EqualTo(1.2f).Within(0.0001f));
            Assert.That(capsuleSurface - faceCoordinate, Is.EqualTo(gap).Within(0.0001f));
            Assert.That(PushPullLogic.HasSocketClearance(point, PushPullLogic.FaceCenter(face, half), normal, radius), Is.True);
            Assert.That(PushPullLogic.HasSocketClearance(point - normal * (gap + 0.01f),
                PushPullLogic.FaceCenter(face, half), normal, radius), Is.False);
        }

        [Test]
        public void AxisLockedInputProjectsOntoFaceAxisAndHonorsRails()
        {
            NVector3 projected = PushPullLogic.ProjectAxisLockedInput(new NVector3(1f, 0f, 1f), NVector3.UnitZ, true, true);
            NVector3 railed = PushPullLogic.ProjectAxisLockedInput(new NVector3(1f, 0f, 1f), NVector3.UnitX, false, true);
            Assert.That(projected, Is.EqualTo(NVector3.UnitZ));
            Assert.That(railed, Is.EqualTo(NVector3.Zero));
        }

        [Test]
        public void PhysicsPlayerDeltaIsClampedAtConfiguredLag()
        {
            NVector3 capped = PushPullLogic.ClampDeltaByLag(new NVector3(0.1f, 0f, 0f), new NVector3(0.2f, 0f, 0f), 0.15f);
            Assert.That(capped.X, Is.EqualTo(0.05f).Within(0.0001f));
        }

        [Test]
        public void KinematicPairOffsetStaysConstantAfterEverySharedStep()
        {
            PairPose pair = new PairPose(NVector3.Zero, NQuaternion.Identity, new NVector3(0f, 0f, 1.2f), NQuaternion.Identity);
            NVector3 offset = pair.playerPosition - pair.objectPosition;
            NVector3[] directions = { NVector3.UnitX, -NVector3.UnitX, NVector3.UnitZ, -NVector3.UnitZ };
            foreach (NVector3 direction in directions)
            for (int i = 0; i < 25; i++)
            {
                pair = PushPullLogic.Translate(pair, direction * 0.01f);
                Assert.That(NVector3.Distance(pair.playerPosition - pair.objectPosition, offset), Is.LessThan(0.01f));
            }
        }

        [Test]
        public void GridSnapRoundsGroundAxesAndPreservesHeight()
        {
            Assert.That(PushPullLogic.SnapToGrid(new NVector3(1.24f, 2f, -0.76f), 0.5f),
                Is.EqualTo(new NVector3(1f, 2f, -1f)));
        }

        static PairPose IdentityPair() => new PairPose(NVector3.Zero, NQuaternion.Identity, NVector3.Zero, NQuaternion.Identity);

        sealed class FakeSweep : IPushPullSweep
        {
            public float objectDistance = float.PositiveInfinity;
            public float playerDistance = float.PositiveInfinity;
            public bool rotationClear = true;
            public bool ground = true;
            public float SweepObject(PairPose from, NVector3 delta) => objectDistance;
            public float SweepPlayer(PairPose from, NVector3 delta) => playerDistance;
            public bool CanRotate(PairPose from, PairPose to, float maxStepDegrees) => rotationClear;
            public bool HasGroundSupport(PairPose pose) => ground;
        }
    }
}
