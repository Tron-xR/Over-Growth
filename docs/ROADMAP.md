# Roadmap (tick as done; [M] = manual Unity editor step)

## M0 — Setup
- [ ] [M] Install Unity LTS, create 3D URP project in this folder (Assets/ already scaffolded)
- [ ] [M] Install packages: Input System, Cinemachine (optional), TextMeshPro, Test Framework
- [ ] git init, enable Git LFS, first commit
- [ ] Copy concept art + reference video into Assets/Art/Concepts
- [ ] [M] Follow docs/SETUP.md steps 1-17
- [ ] [M] Run Game > Setup > Create Art Style Volume; add SSAO renderer feature
- [x] Decide art direction A vs B (docs/ART_STYLE.md) and record it

## M1 — Greybox movement (vertical slice A)
- [x] GameState + SaveSystem skeleton (SaveCoordinator persists flags, loadout, battery, position, and area)
- [x] PlayerController (walk/run/dash) + FixedFollowCamera
- [x] Battery + drain + HUD bar
- [x] RespawnManager + RespawnPoint (fade-out, teleport, refill, fade-in)
- [x] Greybox scene with capsule player

## M1.5 — Look dev
- [x] LabCourtyard: Death's Door-style camera, movement, generated low-poly scene, stylized shader, DoF/lighting, and block puzzle (+PlayMode tests)
- [ ] [M] Playtest LabCourtyard and tune feel in Assets/Data/Courtyard
- [ ] DofFocus on camera, tune DoF/lighting in greybox
- [ ] Pick 1 free environment kit, log in ASSET_LICENSES.md, dress one test room
- [ ] Model jar-brain + wheel base in Blender, import, replace capsule

## M2 — Parts & inventory
- [x] PartData + PartLoadout (+EditMode tests)
- [x] Pickup + inventory UI (Parts tab, slot bar)
- [ ] Wheel base vs legs stats changing movement/drain
- [ ] [M] Open SampleScene, verify catalog/pickup/UI references, then verify pickup, inventory controls, slot bar, and equipped movement/drain in Play Mode

## M3 — Intro sequence + Preservation Room
- [ ] Thought dialogue line data, event runner, one-time intro sequence, and EditMode tests (M3-A code; automated verification pending)
- [ ] [M] Create four intro line assets and wire the black-screen overlay, DialogueBox, DialogueRunner, and IntroSequence in SampleScene (M3-A)
- [ ] Sight fade-in (SenseManager + EditMode tests)
- [ ] [M] Add SenseManager to SampleScene, assign Player and Global Volume; verify intro fade, movement lock, and reload after sight is restored
- [x] Room puzzle code: mobility device + access card pickups, Interactable/PuzzleGate, persistence, and EditMode tests
- [ ] [M] Playtest the wired Preservation Room in SampleScene: verify both pickups/flags, locked thought, gate opening, and save/load persistence (setup is complete; checklist in SYSTEMS.md)
- [ ] Lab reveal (music drop, flicker lights)

## M3.5 — Level 1: Escape the Lab (docs/LEVEL_01_LAB.md)
- [ ] Stage 1: grey-box B4 Cold Storage and B3 Ward, charging dock, Ward Arm part
  - [x] B3 Ward grey-box (`LabWard`) and Ward Arm part
  - [ ] B4 Cold Storage and charging dock
- [ ] Stage 2: B2 Power Floor with power cells, sockets, lift and the return to the jar
- [ ] Stage 3: Custodian (round, lamp, catch and respawn)
- [ ] Stage 4: B1 Machine Bay with Core Transfer, porter robot and gate
- [ ] Stage 5: join LabCourtyard, build the overlook
- [ ] [M] Playtest the full grey-box before starting art

## M4 — Gates, puzzles, logs
- [x] Interactable + PuzzleGate (flags)
- [x] Push/pull block and carryable item code (contact force scaling, safe pickup/drop/throw, reset) + EditMode logic tests
- [ ] [M] Assign PushableConfig assets to SampleScene props and verify contact push, safe E toggle drop, blocked drops, weight slowdown, throw, and kill-plane reset; prefab checklist in SYSTEMS.md
- [ ] Logs + Logs tab, collectibles + Collectibles tab

## M5 — Abilities
- [ ] Ability framework + AbilityController
- [ ] Core Transfer + PossessableRobot
- [ ] Abilities 2–4 (design first in CONTENT.md)

## M6 — City + NPCs
- [ ] Old man (recharge + respawn dialogue)
- [ ] Scavenger (shop: parts for currency/collectibles)
- [ ] Map tab + area unlocks

## M7 — Content, polish, build
- [ ] Hidden areas + shiny quest + post-game
- [ ] Audio pass, VFX, hand-painted assets
- [ ] Save/load hardening, settings, controller support
- [ ] PC build, then console dev-kit pass
