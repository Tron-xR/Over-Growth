#if UNITY_EDITOR
using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;

namespace Game.Interaction.PlayMode.Tests
{
    public class LabWardPlayTests : ScenePlayTests
    {
        protected override string ScenePath => "Assets/Scenes/LabWard.unity";

        /// One continuous run from start to lift, with no teleporting, so it also proves every room connects.
        [UnityTest, Timeout(240000)]
        public IEnumerator TheWholeFloorCanBeFinished()
        {
            // Ward 1: push.
            Transform bed = GameObject.Find("Bed 1").transform;
            yield return Walk(13f, 4.5f, 12f, 2.6f);
            yield return Grip(Vector3.left, true);
            yield return Push(Vector3.left, () => bed.position.x <= 4.6f);
            yield return Push(Vector3.forward, () => Flag("puzzle.ward_bed_1"));
            Assert.That(Flag("puzzle.ward_bed_1"), Is.True, $"Bed 1 stopped at {bed.position}.");
            yield return Release();
            yield return new WaitForSeconds(2f);

            // Ward 2: pulling alone must not reach the plate.
            bed = GameObject.Find("Bed 2").transform;
            yield return Walk(7f, 2.5f, 4f, 2.5f, 2f, 4f, -1f, 4.5f, -4f, 4.5f, -4f, 5.8f);
            yield return Grip(Vector3.forward, true);
            yield return Push(Vector3.back, () => bed.position.z <= 4f);
            yield return Push(Vector3.left, () => bed.position.x <= -7f);
            yield return Push(Vector3.back, () => false, 3f);
            Assert.That(Flag("puzzle.ward_bed_2"), Is.False, "The bed should need a push from behind.");
            yield return Release();
            yield return Walk(-4.6f, 0.9f, -4.6f, 4.6f, -7f, 4.4f);
            yield return Grip(Vector3.back, true);
            yield return Push(Vector3.back, () => Flag("puzzle.ward_bed_2"));
            Assert.That(Flag("puzzle.ward_bed_2"), Is.True, $"Bed 2 stopped at {bed.position}.");
            yield return Release();
            yield return new WaitForSeconds(2f);

            // The machine is too heavy until the arm is equipped.
            Transform machine = GameObject.Find("Conversion Machine").transform;
            yield return Walk(-9f, 4.5f, -12f, 4.5f, -17.5f, 6f, -17.5f, 12f, -6.2f, 12f);
            yield return Grip(Vector3.right, false);
            yield return Walk(-17.5f, 12f, -17.5f, 6f, -16f, 3f);
            object inventory = Get(player, "Inventory");
            var owned = (IList)Get(inventory, "Owned");
            Assert.That(owned.Count, Is.EqualTo(1), "Walking over the arm should collect it.");
            Assert.That(inventory.GetType().GetMethod("Equip").Invoke(inventory, new[] { owned[0] }), Is.True);
            yield return Walk(-17.5f, 6f, -17.5f, 12f, -6.2f, 12f);
            yield return Grip(Vector3.right, true);
            yield return Push(Vector3.right, () => machine.position.x >= 0f, 20f);
            Assert.That(machine.position.x, Is.GreaterThanOrEqualTo(0f));
            yield return Release();

            yield return Walk(-2.2f, 10.2f, 3f, 10.2f, 18f, 12f);
            Assert.That(Flag("door.lab_lift_b4"), Is.True, "Reaching the lift should finish the floor.");
        }

        IEnumerator Walk(params float[] xz)
        {
            for (int i = 0; i < xz.Length; i += 2)
            {
                var point = new Vector3(xz[i], 0f, xz[i + 1]);
                yield return WalkTo(point, 8f);
                Vector3 left = player.transform.position - point;
                left.y = 0f;
                Assert.That(left.magnitude, Is.LessThan(0.6f), $"Blocked on the way to {point}, at {player.transform.position}.");
            }
        }

        IEnumerator Grip(Vector3 facing, bool expected)
        {
            for (float end = Time.time + 0.12f; Time.time < end;) { World(facing * 0.5f); yield return null; }
            yield return PressInteract();
            string state = Get(Single("Game.Puzzle.PushPullGrabber"), "State").ToString();
            Assert.That(state, Is.EqualTo(expected ? "Gripping" : "Idle"), $"At {player.transform.position}.");
        }

        IEnumerator Release() => PressInteract();

        IEnumerator PressInteract()
        {
            InputSystem.QueueStateEvent(pad, new GamepadState(GamepadButton.RightShoulder));
            yield return null;
            Stick(Vector2.zero);
            yield return new WaitForSeconds(0.5f);
        }

        IEnumerator Push(Vector3 direction, System.Func<bool> done, float timeout = 10f)
        {
            for (float end = Time.time + timeout; Time.time < end && !done();) { World(direction); yield return null; }
            Stick(Vector2.zero);
            yield return new WaitForSeconds(0.3f);
        }

        static bool Flag(string flag) => (bool)TypeOf("Game.Core.GameState").GetMethod("Has").Invoke(null, new object[] { flag });
    }
}
#endif
