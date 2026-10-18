# Push/pull physics comparison — Phase 1 design

**Status:** proposal only. Keep the existing `GripBlock`; do not choose or remove a mode until the hand comparison is complete.

## Goal and acceptance criteria

Add a second, physics-driven grip mode so the same block interaction can be compared against the current kinematic pair.

- `GripConfig.mode` selects `KinematicPair` (default/current behavior) or `PhysicsDriven` per block.
- Both modes keep the current E interaction, deterministic candidate selection, fixed-face socket snap, locked facing, prompts, `grab.snap` lock, too-heavy thought, kill-plane reset, and release on respawn/disable.
- Physics-driven blocks use a dynamic Rigidbody with rotation frozen, Continuous collision detection, interpolation, configured mass and low-friction material. The implementation uses Unity 6 `Rigidbody.linearVelocity`.
- In `FixedUpdate`, the physics adapter follows `player.position + socketOffset` using proportional target velocity, max-speed clamp and mass/force-based acceleration. PhysX resolves world contacts; there are no custom movement sweeps in this mode.
- Before a CharacterController step, pure logic limits the requested ground-plane displacement so the player cannot increase block lag beyond `maxLag`. A blocked block therefore makes the player stop at that limit. The block can lag within the configured bound, which is the intended feel difference from `KinematicPair`.
- Player/block collision is ignored only while the grip is active and is restored only after confirming the pair does not overlap. Release zeros `linearVelocity` and `angularVelocity`. Too-heavy blocks remain still and show one thought line.
- The test room contains light and heavy examples for both modes. The light pair has equal collider size, mass, socket gap and spawn conditions so the mode is the only comparison variable. Both are placed in clear space with the wall and corner available for follow-up tests.
- EditMode tests cover target/error math, velocity clamping, acceleration from force/mass, too-heavy behavior, max-lag movement gating, and zero/large-error edge cases.

## Design

Keep `GripBlock` as the single `Interactable` seen by `PlayerInteractor`, so interaction order and prompts do not depend on which movement mode a block uses. Add a co-located `PhysicsGripBlock` adapter and have `GripBlock` delegate movement/lifecycle to it only when its assigned `GripConfig.mode` is `PhysicsDriven`. The adapter is not a second `Interactable`; this avoids duplicate candidates and keeps the current `PlayerInteractor` state machine intact. The existing kinematic implementation remains the default branch and stays available for comparison.

Put calculations in `PhysicsGripLogic` (plain C# with `System.Numerics` values): compute the target and position error; calculate force/mass-derived speed and acceleration; clamp velocity; and limit a proposed player displacement to the remaining lag budget. The Unity adapter owns Rigidbody configuration and assignments, reads the player and block transforms, moves the CharacterController using the gated input, sets `linearVelocity` in `FixedUpdate`, checks release overlap, and draws target/error/velocity gizmos when `devDebug` is on.

Use a proportional correction: `desiredVelocity = ClampMagnitude(error / fixedDeltaTime * velocityGain, maxSpeed)`, then approach it from the current `linearVelocity` by at most `acceleration * fixedDeltaTime`. Speed and acceleration scale with `PartLoadout.PushPullForce / mass`, using the existing minimum force/mass threshold and caps. The pure lag gate considers the resulting target error after the proposed player movement and scales that movement only as much as required to stay within `maxLag`. Feed that allowed delta through the existing `CharacterController.Move`; its actual collision-limited displacement is the player's achieved movement.

### Why this does not use a FixedJoint

Unity describes a `FixedJoint` as binding two Rigidbody bodies together. This player is moved by a `CharacterController`, not a dynamic Rigidbody. A joint would need a Rigidbody proxy or a converted player controller; either adds a second movement authority that can fight the CharacterController's per-frame movement and the physics solver. It would also enforce a rigid attachment, while this comparison specifically needs bounded lag so the player can yield when the block meets a wall. The Bitesize Social Hub sample uses FixedJoints for networked crate/pot attachment to an animated rig; that is a different ownership and controller setup. The supplied concern about jitter and explosive response when colliding while jointed is another reason to compare a bounded velocity follower first. The physics mode lets PhysX resolve the block's world contacts without applying a joint correction impulse to the player.

## Tuning

Add to `GripConfig`: `mode`, `velocityGain`, `maxLag`, and any distinct speed/acceleration scales or caps needed to keep the physics response independently tunable. Reuse `mass`, friction, grab range, socket gap, force/mass threshold, `speedScale`, `maxSpeed`, `accelerationScale`, `maxAcceleration`, `killPlaneY`, `devDebug`, and the thought line. Use conservative initial values and tune them in the side-by-side room; do not hardcode comparison values in the adapter.

## Files likely to change after approval

- `Assets/Scripts/Puzzle/GripConfig.cs` — mode enum and physics response tuning.
- `Assets/Scripts/Puzzle/GripBlock.cs` — dispatch and shared grip start/release lifecycle; retain the kinematic implementation.
- `Assets/Scripts/Puzzle/PhysicsGripBlock.cs` — thin Unity/PhysX adapter, FixedUpdate controller, lifecycle and dev gizmos.
- `Assets/Scripts/Puzzle/Logic/PhysicsGripLogic.cs` — pure targeting, velocity, weight and lag-gate calculations.
- `Assets/Tests/PhysicsGripLogicTests.cs` — EditMode coverage of the pure calculations.
- `Assets/Scenes/PushPullTestRoom.unity` — four test blocks, side-by-side light comparison and existing wall/corner course.
- `Assets/Data/GripConfig*.asset` — mode-specific configs so the comparison pair can share values except for `mode`.
- `docs/SYSTEMS.md` — document both modes and the comparison setup.

No input actions, packages, art assets, carry/drop/throw behavior, or progression flags need to change. The current interaction candidate remains `GripBlock`; its mode dispatch avoids changing deterministic selection. The physics alternative may feel less exact than the existing fixed-offset pair and may show small lag or solver settling; the room comparison decides whether that tradeoff is desirable.

## Verification plan

**Automated after implementation:** Unity compile; EditMode `PhysicsGripLogicTests`; existing grip/interaction EditMode tests. Review the final diff and preserve all current uncommitted work. No standalone C# build will be treated as proof of Unity compilation.

**MANUAL after implementation:** compare the two light blocks, then test each mode against the wall and corner; compare both heavy blocks; release while moving; collide with another rigidbody; trigger kill-plane and battery respawn while gripping; disable the block while gripping. Record which mode feels more tactile while keeping the player responsive and the block recoverable.

## Reference study and license notes

- Unity Multiplayer Bitesize Social Hub documents crate/pot pickup and drop using FixedJoints attached to an animated rig, with authority transferred to the interacting client. Its repository uses the Unity Companion License for Unity-dependent projects. We will study the interaction concept only and copy no code or assets. [Sample overview](https://github.com/Unity-Technologies/com.unity.multiplayer.samples.bitesize/tree/main/Basic/DistributedAuthoritySocialHub), [repository license](https://raw.githubusercontent.com/Unity-Technologies/com.unity.multiplayer.samples.bitesize/main/LICENSE.md).
- A Unity Discussions report describes a CharacterController unexpectedly displacing a moving Rigidbody and notes that two-way collision-layer filtering cannot make the Rigidbody ignore the controller while still allowing the controller to respond to the Rigidbody. This supports keeping pair collision ignored during grip and explicitly gating player movement against measured block lag. It is an older community report, so treat it as a failure mode to test rather than a current Unity guarantee. [Discussion](https://discussions.unity.com/t/prevent-charactercontroller-from-pushing-rigidbodies/660569).
- Punky12868's Advanced Grab System describes mass-aware physics grabbing, harder control for heavier objects, a break distance, and visible grab-point feedback. The repository page states MIT License. We will use those high-level ideas only and write project-specific code from scratch. [Repository and README/license note](https://github.com/Punky12868/Unity-Advanced-Grab-System).
- Unity's FixedJoint manual says the joint constrains one Rigidbody's motion relative to another. [FixedJoint manual](https://docs.unity.cn/6000.2/Documentation/Manual/class-FixedJoint.html).

## MANUAL checklist: test-room wiring after approval

1. Open `Assets/Scenes/PushPullTestRoom.unity`; keep its current floor, player, respawn point, wall and corner.
2. Keep the existing block as `Light Kinematic`, assign a light `GripConfig` with `mode = KinematicPair`, and record its mass and collider dimensions.
3. Duplicate it as `Light Physics` in adjacent clear space. Match transform scale, BoxCollider, mass, socket gap, grab range and movement tuning; set only `mode = PhysicsDriven`. Add/assign the `PhysicsGripBlock` adapter and enable interpolation, continuous collision detection and frozen rotation through the implementation/config.
4. Duplicate a heavy block for each mode, assign matching heavy configs, and label them `Heavy Kinematic` and `Heavy Physics`.
5. Leave enough clear ground around the comparison blocks, with the wall and corner outside the initial interaction radius. Run **Game > Dev > Validate Test Room** and expect no overlapping non-trigger colliders.
6. Press Play and compare E snap, free movement, start/stop feel, wall/corner behavior, heavy-block thought, release, block collisions and respawn recovery. Confirm the physics pair never exceeds its configured max lag and collision/locks restore on release.
