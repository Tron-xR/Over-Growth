# M1–M3 Polish Audit and Plan

## Audit basis

This is a static source audit. No Editor session, automated tests, build, or gameplay run was performed, so findings describe code and serialized scene data only. `docs/ROADMAP.md` still has M3 entries unchecked although this audit was requested on the basis that M1–M3 are complete; that discrepancy is not treated as proof of runtime incompleteness.

The working tree already contains uncommitted edits to the block-grip system, project settings, `docs/SYSTEMS.md`, and `docs/CONTENT.md`, plus an untracked `docs/REFERENCES.md`. Those files were left untouched. The separate `block-grip-rework` branch points at a WIP commit; its incomplete state is listed explicitly below. Findings about current scene/code are not claims that those dirty changes have been integrated or verified.

## Findings

| Area | Finding (source observation) | Severity | Evidence |
|---|---|---:|---|
| Movement | Normal movement applies requested speed directly each frame; there is no acceleration/deceleration state. The input threshold is `sqrMagnitude > 0.01` (magnitude about 0.1). Turning is capped by `turnSpeed` (default 720 degrees/sec). This leaves no tuning for the reference's near-instant acceleration plus short ease-out. | Medium | `Assets/Scripts/Player/PlayerController.cs:81`, `Assets/Scripts/Player/PlayerStats.cs:8` |
| Movement | Dash is a fixed-speed forward coroutine for `dashTime`, with a `Time.time` cooldown and one up-front battery spend. Default stats are 14 speed, 0.18 seconds, 0.8 second cooldown, and 2 battery. The dash ignores steering and has no tunable easing/braking profile. CharacterController.Move supplies collision response, but no source test checks dash against walls, slopes, steps, or ledges. | Medium | `Assets/Scripts/Player/PlayerController.cs:104`, `Assets/Scripts/Player/PlayerStats.cs:10` |
| Movement | Gravity is applied separately after horizontal movement. There is no explicit ground-edge grace, slope response, or wall-slide logic in PlayerController; behavior therefore depends on CharacterController settings and Unity collision behavior. The serialized scene settings were not runtime-checked. | Medium | `Assets/Scripts/Player/PlayerController.cs:81` |
| Camera | Camera position uses `SmoothDamp` with a 0.15 second serialized default and a fixed offset; target loss simply returns. The component contains no wall/edge collision correction or look-ahead. | Medium | `Assets/Scripts/CameraRig/FixedFollowCamera.cs:8` |
| Camera | DoF focus distance is set to camera-to-player distance in LateUpdate. There is no guard for a Volume profile without DoF beyond a null check after `TryGet`; focus runs independently of camera target readability or interaction occlusion. | Low | `Assets/Scripts/CameraRig/DofFocus.cs:14` |
| Battery/HUD | Battery drain is exposed in BatteryConfig; moving uses base drain multiplied by part drain and run multiplier, idle uses a small separate drain. HUD renders only a fill amount, with no low-battery state, number, or distinct refill/depletion feedback. | Medium | `Assets/Scripts/Player/Battery.cs:24`, `Assets/Scripts/Player/BatteryConfig.cs:8`, `Assets/Scripts/UI/BatteryHud.cs:24` |
| Respawn/fall | `RespawnManager.Update` tracks safe positions only while grounded and above killY, then starts the existing respawn path when below killY. `RespawnConfig` defaults killY to -5 while its tooltip says the greybox floor is Y=0. The fade duration remains a serialized MonoBehaviour value (1 second in SampleScene), not a tuning asset value. | Low | `Assets/Scripts/World/RespawnManager.cs:47`, `Assets/Scripts/World/RespawnConfig.cs:8`, `Assets/Scenes/SampleScene.unity:2054` |
| Respawn/fall | Save load checks finite coordinates, killY and whether the saved area exists, then teleports to the configured current-area RespawnPoint on invalid data. If the current area has no registered point, the fallback helper throws; the regular fall respawn logs an error but continues without teleporting. | High | `Assets/Scripts/Core/SaveCoordinator.cs:40`, `Assets/Scripts/World/RespawnManager.cs:83`, `Assets/Scripts/World/RespawnManager.cs:104` |
| Respawn/fall | SaveCoordinator persists the last safe position returned by the tracker, and does not skip flags/parts/battery/area when the player falls. This logic has EditMode coverage for thresholds, guard, safe tracking and invalid positions, but no PlayMode test exercises a full manager/save/load cycle. | Low | `Assets/Scripts/Core/SaveCoordinator.cs:70`, `Assets/Tests/RespawnLogicTests.cs:8` |
| Props | CarryableItem and PushPullBlock capture start transforms in Awake and reset when unparented/below their configured kill plane. Carryable drop searches downward and uses collider bounds to snap, then checks overlap candidates. This source path is not covered by the EditMode suite; existing PlayMode drop tests are present but have not been run in this audit. | Low | `Assets/Scripts/Puzzle/CarryableItem.cs:26`, `Assets/Scripts/Puzzle/CarryableItem.cs:156`, `Assets/Scripts/Puzzle/PushPullBlock.cs:45`, `Assets/Tests/PlayMode/InteractionPhysicsTests.cs:27` |
| Parts/inventory | PartLoadout enforces slot capacity and aggregates speed/drain/push force multiplicatively; PartInventory owns and restores parts. Pickup emits its owned flag and SaveCoordinator serializes owned/equipped IDs. No source-level evidence establishes the feel/readability of pickup feedback. | Low | `Assets/Scripts/Parts/PartLoadout.cs:18`, `Assets/Scripts/Parts/PartInventory.cs:21`, `Assets/Scripts/World/PartPickup.cs:20`, `Assets/Scripts/Core/SaveCoordinator.cs:70` |
| Parts/inventory | Inventory panel lists slot cost, speed multiplier and drain multiplier, but not push/pull force. Rows are runtime-created `UnityEngine.UI.Button`s; no explicit keyboard/gamepad selection or navigation setup is assigned in this script. | Medium | `Assets/Scripts/UI/InventoryUI.cs:83`, `Assets/Scripts/UI/InventoryUI.cs:131` |
| Interaction | At audit time, `Controls.inputactions` defined Throw with keyboard F and gamepad West bindings and `ThrowAction.asset` referenced it, but the SampleScene `PlayerInteractor.throwAction` field was null. The approved polish session has since assigned the existing action reference in SampleScene; runtime throwing remains unverified. | High (resolved, runtime check pending) | `Assets/Data/Controls.inputactions:64,258-269`, `Assets/Data/ThrowAction.asset:13-16`, `Assets/Scenes/SampleScene.unity:1209`, `Assets/Scripts/Puzzle/PlayerInteractor.cs:39` |
| Interaction | State label and interaction debug display are gated by `BlockConfig.devDebug`, which defaults false in the serialized asset. Interaction prompts now display in normal play; HUD state and block gizmos/logs remain debug-only. | Medium | `Assets/Scripts/Puzzle/PlayerInteractor.cs:67`, `Assets/Scripts/Puzzle/BlockConfig.cs:25`, `Assets/Data/BlockConfig.asset:1` |
| Interaction | Main-branch selection measures distance to the nearest enabled non-trigger collider bounds and breaks exact distance ties by block/carryable priority then instance ID. This is deterministic by source logic; the audit did not run the tie tests. | Low | `Assets/Scripts/Puzzle/PlayerInteractor.cs:148`, `Assets/Tests/PushPullLogicTests.cs:160` |
| Interaction | Main-branch carry slowdown is calculated from object mass; current carry configs and weights determine the actual amount. There is no source-side carry animation/strain/audio feedback. | Medium | `Assets/Scripts/Puzzle/CarryableItem.cs:23`, `Assets/Scripts/Puzzle/Logic/PushPullLogic.cs:32` |
| Interaction | **`block-grip-rework` incomplete, exact state:** branch tip is WIP commit `b7f954d`. `PushPullBlock.cs:101` references undeclared `gripBlockTargetRotation`; `PushPullLogicTests.cs:115` still calls removed `MovementYawDegrees`. These are compile blockers by source inspection. Its `PlayerInteractor.FindClosest` still iterates a HashSet and compares target transform-pivot distance (`PlayerInteractor.cs:134-146`), with no bounds-distance/tie-priority/instance-ID rule. The WIP uses a world-space `gripOffset` (`PushPullBlock.cs:27,128,167`), sets block position from player position plus that offset, and ignores player/block collision for the duration of grip; player orientation is initially snapped, but the branch contains no completed automated proof of constant socket offset, no overlap, or wall/corner movement. | High | `block-grip-rework:Assets/Scripts/Puzzle/PushPullBlock.cs:101`; `block-grip-rework:Assets/Tests/PushPullLogicTests.cs:115`; `block-grip-rework:Assets/Scripts/Puzzle/PlayerInteractor.cs:134-146`; `block-grip-rework:Assets/Scripts/Puzzle/PushPullBlock.cs:27,128,167` |
| Interaction | The current working tree has additional uncommitted block-grip edits beyond that branch snapshot. This audit did not compile them or treat them as merged. Existing PlayMode grip cases use `GripPairTestHarness` and disable PlayerController while the harness moves the pair; they do not drive the production MoveGrip method. | High | `Assets/Tests/PlayMode/InteractionPhysicsTests.cs:53`, `Assets/Tests/PlayMode/GripPairTestHarness.cs:23` |
| Gates/puzzles | PuzzleGate requires both configured flags, shows the locked thought through DialogueRunner, disables blocker and closed visual, and stores its open flag for reload. No opening animation, sound, or distinct success feedback is present in this class. | Low | `Assets/Scripts/Puzzle/PuzzleGate.cs:35`, `Assets/Scripts/Puzzle/PuzzleGate.cs:83` |
| Intro/senses | IntroSequence removes `ui.intro_sequence` only on the already-complete or successful playback path. If DialogueRunner reports failure, the coroutine exits before unlock, flag set or black-screen cleanup. | High | `Assets/Scripts/UI/IntroSequence.cs:54` |
| Intro/senses | SenseManager takes `sense.sight` before checking its Volume profile. If required Volume overrides are missing, `CacheProfile` returns false and Start exits without removing the lock. `OnDisable` stops its fade and unsubscribes but does not remove the lock. Disable/re-enable lifecycle does not restart Start. | High | `Assets/Scripts/Senses/SenseManager.cs:27`, `Assets/Scripts/Senses/SenseManager.cs:49`, `Assets/Scripts/Senses/SenseManager.cs:34` |
| Intro/senses | DialogueBox divides by `charsPerSecond` without a lower-bound check; zero makes the per-character wait unbounded. Its disable path completes a pending line as failure, which reaches the intro lock path above. | Medium | `Assets/Scripts/UI/DialogueBox.cs:60`, `Assets/Scripts/UI/DialogueBox.cs:23` |
| Robustness | Most component event subscriptions have paired unsubscribe methods. `PartInventory` subscribes to its owned `PartLoadout.OnChanged` via an anonymous lambda and never removes it; both objects share the inventory lifetime, so this is not a demonstrated leak, but the subscription is not independently disposable/testable. | Low | `Assets/Scripts/Parts/PartInventory.cs:13` |
| Robustness | SaveSystem writes directly to `save.json` with `File.WriteAllText`; there is no temporary-file/replace strategy. A process interruption during write could leave a truncated save. No corruption-recovery backup path exists. | Medium | `Assets/Scripts/Core/Persistence/SaveSystem.cs:11` |
| Robustness | Delete Save is an Editor-only menu item that deletes `persistentDataPath/save.json` and logs either the deleted or missing path. It does not appear in runtime gameplay code. | Low | `Assets/Scripts/Editor/SaveMenu.cs:7` |
| Test coverage | Pure tests cover loadout, gate conditions, respawn rules, sight progress, control locks and push/pull math. There are no EditMode tests for SaveCoordinator/GameState persistence integration, inventory UI navigation, battery HUD feedback, camera handling, input references, or intro/sense lock cleanup. No test command was run for this report. | Medium | `Assets/Tests/README.md:1` |

## Prioritized backlog

| Priority / task | Acceptance criteria | Likely files | PlayMode tests? | Size |
|---|---|---|---|---:|
| P0 — Release intro and sight locks on every exit | Every success, failure, disable and invalid-configuration path leaves player locks balanced; add focused logic/lifecycle tests. | `IntroSequence.cs`, `SenseManager.cs`, tests | Yes, for component lifecycle | S |
| P0 — Repair and finish `block-grip-rework` compile + pair contract | Branch compiles; removed yaw references gone; production block/player preserve a fixed socket offset, do not overlap, do not rotate, and collide/slide together at walls and corners; release restores collisions and upright constraints. | `PushPullBlock.cs`, `PushPullLogic.cs`, `PlayerInteractor.cs`, `BlockConfig.cs`, EditMode and PlayMode tests | Yes | M |
| P0 — Wire Throw in SampleScene | Throw action is part of the project's active action asset with keyboard/gamepad bindings, assigned and enabled on PlayerInteractor; carrying then throwing demonstrably exits carry state and lands safely. | `Controls.inputactions`, action reference asset, `SampleScene.unity`, `PlayerInteractor.cs`, PlayMode tests | Yes | S |
| P1 — Calibrate movement response | Expose acceleration/deceleration and deadzone in PlayerStats; tune against “tight, no slide”; test stop distance, turn timing, dash cooldown and wall/edge collision in representative PlayMode cases. | `PlayerController.cs`, `PlayerStats.cs`, `PlayerStats.asset`, EditMode/PlayMode tests | Yes | M |
| P1 — Camera readability pass | Measure follow lag and player framing; add only the needed wall/edge handling/look-ahead tunables; confirm player remains readable around room geometry and DoF focus stays on player. | `FixedFollowCamera.cs`, `DofFocus.cs`, camera config asset/scene, PlayMode/manual checklist | Yes | M |
| P1 — Add battery state feedback | HUD has readable low-battery and refill/depletion feedback while retaining accessible fill indication; threshold/color/pulse timings are configured in a ScriptableObject. | `BatteryHud.cs`, `BatteryConfig.cs`, `BatteryConfig.asset`, tests | Yes | S |
| P1 — Reliable save/respawn fallback | A missing current-area RespawnPoint fails safely with a clear diagnostic; save writes survive interruption or recover from a backup; integration tests cover invalid save, missing area and restart. | `RespawnManager.cs`, `SaveCoordinator.cs`, `SaveSystem.cs`, tests | Yes | M |
| P1 — Make interaction feedback and weights legible | Prompts are available in normal play, pickup/drop/throw and grip/release have immediate feedback; player can read push force and weight; heavy objects communicate strain without obscuring control. | `PlayerInteractor.cs`, `CarryableItem.cs`, `PushPullBlock.cs`, configs, `docs/SYSTEMS.md` | Yes | M |
| P2 — Inventory navigation and stat clarity | Controller can focus, navigate, equip, unequip and close; selected/equipped states are visually distinct; show push/pull force and all relevant part effects. | `InventoryUI.cs`, `PartData.cs`, scene UI setup, tests/manual | Yes | M |
| P2 — Gate success and persistence feedback | Opening has a clear visual/audio or text cue that fits existing art; saved open state and collected flags persist through an actual reload. | `PuzzleGate.cs`, `SampleScene.unity`, `GameState.cs`, PlayMode tests | Yes | S |
| P2 — Validate room interaction end-to-end | Manual room pass confirms both items, locked hint, gate interaction, carry/drop/throw and recovery from missed throws; record expected checkpoints and outcomes. | `SampleScene.unity`, `docs/SYSTEMS.md`, `docs/CONTENT.md` | Yes, plus MANUAL | S |

## Proposed independently verifiable sessions

1. **S — Lock cleanup:** fix IntroSequence/SenseManager release paths; verify focused lifecycle tests and a manual intro/sight completion/failure pass.
2. **M — Grip branch completion:** repair compile blockers and finish the production rigid-pair behavior; run EditMode math/tie tests and PlayMode movement, obstacle, release, upright and overlap tests.
3. **S — Throw wiring:** bind/assign action and verify pickup → throw → landing in a PlayMode scene test.
4. **M — Movement response:** expose and tune acceleration, braking and deadzone; verify stop/turn/dash/collision cases independently of camera changes.
5. **M — Camera readability:** validate follow offset/smoothing and obstruction handling with the player visible around representative room edges; inspect DoF interaction.
6. **S — Battery feedback:** implement low/refill cues and test threshold/state transitions.
7. **M — Save/respawn robustness:** add safe fallback and atomic/recoverable save behavior; test save/load/restart and missing-area handling.
8. **M — Interaction and inventory feel:** add normal-play prompts and readable weight/stat feedback, then verify controller-driven inventory and interaction loops.
9. **S — Gate polish and room verification:** add opening feedback, test reload persistence, and complete the short MANUAL room checklist.

## Values to expose in ScriptableObjects

- **PlayerStats:** input deadzone; acceleration and deceleration; turn response; dash startup/active/recovery timing, distance/speed curve, cooldown and cost (existing walk/run/dash speeds, turn speed and battery cost already live here).
- **Camera config (new or existing data asset):** follow offset, smoothing time, look-ahead amount/speed, obstruction margin/recovery time, framing limits. Avoid exposing values until a camera design is chosen.
- **BatteryConfig:** existing drain values plus low threshold and low/refill visual timing or pulse strength.
- **RespawnConfig:** existing killY plus fade duration and any respawn settle/fade hold timing (currently fade duration is on RespawnManager).
- **CarryConfig:** existing mass, drag, friction, grab range, drop clearance/search, throw speed/arc and player-collision-ignore time; consider weight-to-walk-speed curve controls instead of a fixed formula.
- **BlockConfig:** existing mass/friction/drag/grip speed/acceleration/deceleration/socket gap/snap duration/axis mode/grid; consider separate push and pull effort/speed response if playtesting says they need different feel.
- **Interaction/UI config (new only if values are shared):** prompt range/style/timing, low-key pickup confirmation duration, heavy-effort feedback threshold. Keep text/art presentation outside gameplay tuning unless it actually needs runtime tuning.

## Open design questions

1. Should normal movement have a tiny ease-out only, or should stopping be effectively instant to match the strict “no slide” reference?
2. Should dash remain a straight fixed-distance burst, or can it be steered slightly while preserving the current fixed camera?
3. Do you want obstruction-aware camera movement, or should room geometry be authored to keep the fixed camera clear?
4. Should low battery be conveyed through HUD alone, a diegetic cue, or both?
5. Should carry slowdown be continuous by mass or use a few authored weight classes with distinct effort feedback?
6. For blocks, should free movement remain the default, or should a block stay aligned to the selected face/grip axis? Should release grid snapping remain off?
7. What exact gameplay feedback is acceptable for gate opening (brief animation, sound, thought line), given the no-art-change constraint?
8. Should a missing RespawnPoint be treated as a fatal scene setup error or fall back to a serialized scene start transform?
9. Is the `block-grip-rework` branch still the intended base for the unfinished work, despite its WIP/non-compiling commit, or should the polish be based on the current main branch plus the existing dirty working-tree edits?

## MANUAL verification still required

- In SampleScene, inspect the camera around walls/edges, player readability and DoF focus.
- Walk, stop, turn, dash into representative walls, cross steps/slopes, and approach floor edges; compare with the feel targets.
- Watch battery while idle/moving/running, at low charge, at depletion and after refill.
- Complete the Preservation Room with and without required items, open the gate, restart/load, and confirm pickups and gate state.
- Test part pickup, equip/unequip through keyboard and controller, and check readable stats/feedback.
- Test carrying, drop in open/wall/support layouts, throw, grip movement in diagonal/wall/corner cases, release, and prop fall reset.
- Force dialogue failure/disable and sight Volume misconfiguration in a disposable test setup; confirm the player can recover control after the lock fixes.
- Run `Game > Dev > Delete Save` only when intentionally clearing the local test save; confirm the logged path.

## Implementation follow-up

Approved choices: continue on the current `main` workspace with its existing edits; keep the gripped block upright at a fixed orientation. No art direction or package changes were made.

The polish changes now present in the workspace cover lock cleanup, movement acceleration/deceleration/deadzone tuning, camera obstruction response, battery low/refill cues, save backup recovery and respawn fallback, interaction prompt and inventory navigation clarity, gate persistence coverage, and the grip orientation correction. `RespawnConfig` now also owns fade duration. The sample scene's Throw reference is assigned. The test cases for candidate ordering were corrected so every parameterized row supplies all arguments.

Observed automated results from this work session:

- EditMode: `PushPullLogicTests|MovementResponseTests|SaveSystemTests|RespawnLogicTests` passed, 43/43.
- PlayMode: the full batch and then the focused diagonal grip test both stalled during Unity assembly reload; neither produced a fresh test result. PlayMode verification for the final workspace is therefore incomplete.
- Earlier focused PlayMode runs during this same polish pass returned passes for intro/sight lock cleanup (2/2), battery HUD (1/1), camera obstruction (1/1), inventory selection restore (1/1), missing respawn fallback (1/1), and gate persistence (1/1). Those results predate the latest grip-orientation and respawn-config edits.

The remaining work is hands-on feel calibration and a final PlayMode rerun once Unity batch automation is available. Do not treat the movement/camera values as playtest-calibrated from source tests alone.
