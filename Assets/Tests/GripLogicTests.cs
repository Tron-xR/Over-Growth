using System;
using System.Numerics;
using Game.Puzzle.Logic;
using NUnit.Framework;

namespace Game.Puzzle.Tests
{
    public class GripLogicTests
    {
        static readonly Vector3 Center = Vector3.Zero;
        static readonly Vector3 HalfExtents = new Vector3(0.5f, 0.5f, 0.5f);

        [Test]
        public void TangentialFloorContactDoesNotBlockHorizontalMovement()
        {
            Assert.That(GripLogic.IsBlockingNormal(Vector2.UnitX, Vector3.UnitY), Is.False);
            Assert.That(GripLogic.IsBlockingNormal(Vector2.UnitY, Vector3.UnitY), Is.False);
            Assert.That(GripLogic.IsBlockingNormal(Vector2.UnitX, -Vector3.UnitX), Is.True);
            Assert.That(GripLogic.IsBlockingNormal(Vector2.UnitY, -Vector3.UnitZ), Is.True);
        }

        [Test]
        public void ColliderBelowTheSweepBottomIsNotAHorizontalBlocker()
        {
            Assert.That(GripLogic.IsBelowSweep(0f, 0f), Is.True);
            Assert.That(GripLogic.IsBelowSweep(-0.1f, 0f), Is.True);
            Assert.That(GripLogic.IsBelowSweep(0.1f, 0f), Is.False);
        }

        [TestCase(2f, 0f, GripFace.PositiveX)]
        [TestCase(-2f, 0f, GripFace.NegativeX)]
        [TestCase(0.3f, 3f, GripFace.PositiveZ)]
        [TestCase(3f, 0.3f, GripFace.PositiveX)]
        [TestCase(2f, 2f, GripFace.PositiveX)]
        public void ChoosesNearestFaceIncludingDiagonalApproaches(float x, float z, GripFace expected)
        {
            Assert.That(GripLogic.NearestFace(Center, HalfExtents, new Vector3(x, 0f, z)), Is.EqualTo(expected));
        }

        [TestCase(GripFace.PositiveX, 1.05f, 0f)]
        [TestCase(GripFace.NegativeX, -1.05f, 0f)]
        [TestCase(GripFace.PositiveZ, 0f, 1.05f)]
        [TestCase(GripFace.NegativeZ, 0f, -1.05f)]
        public void SocketIsAtFaceCentrePlusRadiusAndGap(GripFace face, float x, float z)
        {
            Vector3 socket = GripLogic.Socket(Center, HalfExtents, face, 1f, 0.5f, 0.05f);
            Assert.That(socket.X, Is.EqualTo(x).Within(0.0001f));
            Assert.That(socket.Y, Is.EqualTo(1f));
            Assert.That(socket.Z, Is.EqualTo(z).Within(0.0001f));
        }

        [Test]
        public void FreeSweepPreservesTheRequestedDeltaAndPairOffset()
        {
            var sweep = new FakeSweep();
            Vector2 player = Vector2.Zero;
            Vector2 block = new Vector2(0f, 1f);
            Vector2 offset = block - player;
            for (int i = 0; i < 10; i++)
            {
                Vector2 delta = GripLogic.ResolvePairDelta(player, block, new Vector2(0.1f, 0.15f), 0.02f, sweep).Delta;
                player += delta;
                block += delta;
                Assert.That(Vector2.Distance(block - player, offset), Is.LessThan(0.0001f));
            }
            Assert.That(player.X, Is.EqualTo(1f).Within(0.0001f));
            Assert.That(player.Y, Is.EqualTo(1.5f).Within(0.0001f));
        }

        [Test]
        public void WallTruncatesOnlyTheBlockedAxisAndSlidesAlongTheOther()
        {
            var sweep = new FakeSweep { BlockHit = (_, delta) => delta.X > 0f ? Hit(0.4f) : GripSweepHit.None };
            Vector2 delta = GripLogic.ResolvePairDelta(Vector2.Zero, new Vector2(0f, 1f), new Vector2(1f, 1f), 0.05f, sweep).Delta;
            Assert.That(delta.X, Is.EqualTo(0.35f).Within(0.0001f));
            Assert.That(delta.Y, Is.EqualTo(1f).Within(0.0001f));
        }

        [Test]
        public void CornerStopsBothAxesBeforeContact()
        {
            var sweep = new FakeSweep { BlockHit = (_, delta) => delta.X != 0f || delta.Y != 0f ? Hit(0.03f) : GripSweepHit.None };
            Vector2 delta = GripLogic.ResolvePairDelta(Vector2.Zero, new Vector2(0f, 1f), new Vector2(1f, 1f), 0.05f, sweep).Delta;
            Assert.That(delta, Is.EqualTo(Vector2.Zero));
        }

        [Test]
        public void PlayerCapsuleBlockingAlsoLimitsTheWholePair()
        {
            var sweep = new FakeSweep { PlayerHit = (_, delta) => delta.X < 0f ? Hit(0.2f, "pillar") : GripSweepHit.None };
            PairDeltaResolution result = GripLogic.ResolvePairDelta(Vector2.Zero, new Vector2(0f, 1f), new Vector2(-1f, 0f), 0.02f, sweep);
            Assert.That(result.Delta.X, Is.EqualTo(-0.18f).Within(0.0001f));
            Assert.That(result.Delta.Y, Is.Zero);
            Assert.That(result.XHit.ColliderName, Is.EqualTo("pillar"));
            Assert.That(result.XHit.Point, Is.EqualTo(new Vector3(2f, 0f, 3f)));
        }

        [Test]
        public void TooHeavyBlockHasNoSpeedOrAcceleration()
        {
            Assert.That(GripLogic.Speed(1f, 3f, 0.5f, 0.9f, 1.8f), Is.Zero);
            Assert.That(GripLogic.Acceleration(1f, 3f, 3f, 5f), Is.EqualTo(1f).Within(0.0001f));
        }

        [Test]
        public void SpeedAndAccelerationDecreaseAsMassIncreases()
        {
            Assert.That(GripLogic.Speed(1f, 2f, 0.25f, 0.9f, 1.8f), Is.LessThan(GripLogic.Speed(1f, 0.8f, 0.25f, 0.9f, 1.8f)));
            Assert.That(GripLogic.Acceleration(1f, 2f, 3f, 5f), Is.LessThan(GripLogic.Acceleration(1f, 0.8f, 3f, 5f)));
        }

        [Test]
        public void AccelerationRampsVelocityOverSeveralSteps()
        {
            float speed = GripLogic.Speed(1f, 0.8f, 0.5f, 0.9f, 1.8f);
            float acceleration = GripLogic.Acceleration(1f, 0.8f, 3f, 5f);
            Vector2 desired = GripLogic.DesiredVelocity(Vector2.UnitX, speed);
            Vector2 first = GripLogic.Approach(Vector2.Zero, desired, acceleration, 0.1f);
            Vector2 second = GripLogic.Approach(first, desired, acceleration, 0.1f);
            Assert.That(first.Length(), Is.GreaterThan(0f).And.LessThan(speed));
            Assert.That(second.Length(), Is.GreaterThan(first.Length()).And.LessThan(speed));
        }

        [Test]
        public void PhysicsTargetVelocityIsClampedAndAccelerationRamps()
        {
            Vector3 desired = PhysicsGripLogic.TargetVelocity(new Vector3(10f, 0f, 0f), 0.02f, 8f, 1.5f);
            Assert.That(desired.Length(), Is.EqualTo(1.5f).Within(0.0001f));
            Vector3 first = PhysicsGripLogic.ApproachVelocity(Vector3.Zero, desired, 2f, 0.1f);
            Vector3 second = PhysicsGripLogic.ApproachVelocity(first, desired, 2f, 0.1f);
            Assert.That(first.X, Is.EqualTo(0.2f).Within(0.0001f));
            Assert.That(second.X, Is.EqualTo(0.4f).Within(0.0001f));
        }

        [Test]
        public void PhysicsTargetUsesTheFixedSocketOffset()
        {
            Vector3 player = new Vector3(4f, 1f, -2f);
            Vector3 offset = new Vector3(0.55f, -0.45f, 0f);
            Vector3 target = PhysicsGripLogic.Target(player, offset);
            Assert.That(target, Is.EqualTo(new Vector3(4.55f, 0.55f, -2f)));
            Assert.That(PhysicsGripLogic.Error(target, target - Vector3.UnitZ), Is.EqualTo(Vector3.UnitZ));
        }

        [Test]
        public void PhysicsPlayerGateKeepsTargetErrorWithinMaxLag()
        {
            Vector3 allowed = PhysicsGripLogic.LimitPlayerDelta(Vector3.Zero, new Vector3(1f, 0f, 0f), 0.2f);
            Assert.That(allowed.X, Is.EqualTo(0.2f).Within(0.0001f));
            Assert.That(PhysicsGripLogic.LimitPlayerDelta(new Vector3(0.3f, 0f, 0f), Vector3.UnitX, 0.2f), Is.EqualTo(Vector3.Zero));
            Vector3 recovering = PhysicsGripLogic.LimitPlayerDelta(new Vector3(0.3f, 0f, 0f), -Vector3.UnitX, 0.2f);
            Assert.That(recovering.X, Is.EqualTo(-0.1f).Within(0.0001f));
        }

        [Test]
        public void SocketClearanceKeepsPlayerAndBlockBoundsSeparated()
        {
            Vector3 socket = GripLogic.Socket(Center, HalfExtents, GripFace.PositiveX, 0f, 0.5f, 0.05f);
            float centerDistance = socket.X;
            Assert.That(centerDistance, Is.EqualTo(HalfExtents.X + 0.5f + 0.05f).Within(0.0001f));
        }

        [TestCase(1f, 0f)] [TestCase(-1f, 0f)] [TestCase(0f, 1f)] [TestCase(0f, -1f)]
        [TestCase(0.7071068f, 0.7071068f)] [TestCase(-0.7071068f, 0.7071068f)]
        [TestCase(0.7071068f, -0.7071068f)] [TestCase(-0.7071068f, -0.7071068f)]
        public void OpenFloorMovesFiveMetresInEightDirectionsWithoutStopping(float x, float z)
        {
            var sweep = new FakeSweep();
            var direction = Vector2.Normalize(new Vector2(x, z));
            Vector2 player = Vector2.Zero, block = new Vector2(0f, 1f);
            for (int i = 0; i < 50; i++)
            {
                Vector2 requested = direction * 0.1f;
                Vector2 actual = GripLogic.ResolvePairDelta(player, block, requested, 0.02f, sweep).Delta;
                Assert.That(Vector2.Distance(actual, requested), Is.LessThan(0.0001f));
                player += actual; block += actual;
            }
            Assert.That(player.Length(), Is.EqualTo(5f).Within(0.001f));
            Assert.That(Vector2.Distance(block - player, new Vector2(0f, 1f)), Is.LessThan(0.001f));
        }

        [Test]
        public void GridSnapRoundsThePairPositionWithoutChangingHeight()
        {
            Assert.That(GripLogic.SnapToGrid(new Vector2(1.2f, -0.4f), 1f), Is.EqualTo(new Vector2(1f, 0f)));
            Assert.That(GripLogic.SnapToGrid(new Vector2(1.2f, -0.4f), 0f), Is.EqualTo(new Vector2(1.2f, -0.4f)));
        }

        sealed class FakeSweep : IPairSweep
        {
            public Func<Vector2, Vector2, GripSweepHit> BlockHit = (_, _) => GripSweepHit.None;
            public Func<Vector2, Vector2, GripSweepHit> PlayerHit = (_, _) => GripSweepHit.None;
            public GripSweepHit SweepBlock(Vector2 origin, Vector2 delta) => BlockHit(origin, delta);
            public GripSweepHit SweepPlayer(Vector2 origin, Vector2 delta) => PlayerHit(origin, delta);
        }

        static GripSweepHit Hit(float distance, string name = "wall") =>
            new GripSweepHit(distance, name, new Vector3(2f, 0f, 3f), Vector3.UnitX);
    }
}
