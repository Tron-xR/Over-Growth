using System;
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
        public void GapBehaviorEitherStopsOrAllowsThePair()
        {
            Assert.That(PushPullLogic.ShouldStopAtGap(false, true), Is.True);
            Assert.That(PushPullLogic.ShouldStopAtGap(false, false), Is.False);
            Assert.That(PushPullLogic.ShouldStopAtGap(true, true), Is.False);
        }

        [Test]
        public void HeavyObjectsMoveMoreSlowlyAndTooHeavyForceIsRejected()
        {
            float lightSpeed = PushPullLogic.Speed(1f, 0.8f, 0.35f, 2.4f, 1f);
            float heavySpeed = PushPullLogic.Speed(1.2f, 3.2f, 0.35f, 2.4f, 0.6f);
            Assert.That(lightSpeed, Is.GreaterThan(0f));
            Assert.That(heavySpeed, Is.LessThan(lightSpeed));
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

        [Test]
        public void DiagonalPairVelocityRampsUpWithoutChangingDirection()
        {
            NVector3 target = NVector3.Normalize(new NVector3(1f, 0f, 1f)) * 2f;
            NVector3 velocity = PushPullLogic.Approach(NVector3.Zero, target, 4f, 8f, 0.1f);
            Assert.That(velocity.Length(), Is.EqualTo(0.4f).Within(0.0001f));
            Assert.That(NVector3.Distance(NVector3.Normalize(velocity), NVector3.Normalize(target)), Is.LessThan(0.0001f));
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
            NVector3 offset = new NVector3(0.3f, 0f, 1.2f);
            PairPose pair = new PairPose(NVector3.Zero, NQuaternion.Identity, offset, NQuaternion.Identity);
            var random = new System.Random(117);
            for (int i = 0; i < 100; i++)
            {
                var delta = new NVector3((float)(random.NextDouble() * 0.2 - 0.1), 0f,
                    (float)(random.NextDouble() * 0.2 - 0.1));
                pair = PushPullLogic.ResolveRigidTranslation(pair, delta, 0f, new FakeSweep(), out _);
                Assert.That(NVector3.Distance(pair.objectPosition - pair.playerPosition, offset), Is.LessThan(0.01f));
                Assert.That(NVector3.Distance(PushPullLogic.BlockTargetFromPlayer(pair, offset),
                    pair.objectPosition), Is.LessThan(0.01f));
                Assert.That(pair.playerRotation, Is.EqualTo(NQuaternion.Identity));
                Assert.That(pair.objectRotation, Is.EqualTo(NQuaternion.Identity));
            }
        }

        [Test]
        public void BlockTargetDoesNotDependOnPlayerRotation()
        {
            NVector3 player = new NVector3(2f, 0f, -3f);
            NVector3 offset = new NVector3(0f, 0f, 1.2f);
            PairPose pair = new PairPose(player, NQuaternion.Identity, NVector3.Zero, NQuaternion.Identity);
            NVector3 target = PushPullLogic.BlockTargetFromPlayer(pair, offset);
            for (int degree = 0; degree < 360; degree++)
            {
                pair = new PairPose(player, NQuaternion.CreateFromAxisAngle(NVector3.UnitY, degree * (MathF.PI / 180f)),
                    NVector3.Zero, NQuaternion.Identity);
                Assert.That(PushPullLogic.BlockTargetFromPlayer(pair, offset), Is.EqualTo(target));
            }
        }

        [Test]
        public void SidewaysInputMovesRigidPairSideways()
        {
            PairPose start = new PairPose(NVector3.Zero, NQuaternion.Identity, new NVector3(0f, 0f, 1.2f), NQuaternion.Identity);
            PairPose moved = PushPullLogic.ResolveRigidTranslation(start, NVector3.UnitX * 0.25f, 0f, new FakeSweep(), out _);
            Assert.That(moved.playerPosition, Is.EqualTo(NVector3.UnitX * 0.25f));
            Assert.That(moved.objectPosition, Is.EqualTo(new NVector3(0.25f, 0f, 1.2f)));
        }

        [Test]
        public void RigidPairSlidesAlongWallAndStopsAtCorner()
        {
            PairPose start = new PairPose(NVector3.Zero, NQuaternion.Identity, new NVector3(0f, 0f, 1.2f), NQuaternion.Identity);
            var wall = new FakeSweep { blockObjectX = true };
            PairPose slid = PushPullLogic.ResolveRigidTranslation(start, new NVector3(0.2f, 0f, 0.3f), 0f, wall, out bool wallBlocked);
            Assert.That(wallBlocked, Is.True);
            Assert.That(slid.playerPosition.X, Is.Zero);
            Assert.That(slid.playerPosition.Z, Is.EqualTo(0.3f).Within(0.0001f));

            wall.blockObjectZ = true;
            PairPose corner = PushPullLogic.ResolveRigidTranslation(start, new NVector3(0.2f, 0f, 0.3f), 0f, wall, out _);
            Assert.That(corner.playerPosition, Is.EqualTo(start.playerPosition));
            Assert.That(corner.objectPosition, Is.EqualTo(start.objectPosition));
        }

        [Test]
        public void PlayerCapsuleBlockStopsTheWholePair()
        {
            PairPose start = new PairPose(NVector3.Zero, NQuaternion.Identity, new NVector3(0f, 0f, 1.2f), NQuaternion.Identity);
            PairPose result = PushPullLogic.ResolveRigidTranslation(start, new NVector3(0.2f, 0f, 0.3f), 0f,
                new FakeSweep { blockPlayerZ = true }, out bool blocked);
            Assert.That(blocked, Is.True);
            Assert.That(result.playerPosition, Is.EqualTo(start.playerPosition));
            Assert.That(result.objectPosition, Is.EqualTo(start.objectPosition));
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
            public bool ground = true;
            public bool blockObjectX;
            public bool blockObjectZ;
            public bool blockPlayerX;
            public bool blockPlayerZ;
            public float SweepObject(PairPose from, NVector3 delta) =>
                blockObjectX && delta.X != 0f || blockObjectZ && delta.Z != 0f ? 0f : MathF.Min(objectDistance, delta.Length());
            public float SweepPlayer(PairPose from, NVector3 delta) =>
                blockPlayerX && delta.X != 0f || blockPlayerZ && delta.Z != 0f ? 0f : MathF.Min(playerDistance, delta.Length());
            public bool HasGroundSupport(PairPose pose) => ground;
        }
    }
}
