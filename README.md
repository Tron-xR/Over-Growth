<div align="center">

# 🧠 Over Growth

**A calm, post-apocalyptic puzzle Metroidvania about a brain in a jar who wakes up in the world he helped destroy.**

![Unity](https://img.shields.io/badge/Unity-URP-black?logo=unity)
![Language](https://img.shields.io/badge/C%23-239120?logo=csharp&logoColor=white)
![Platform](https://img.shields.io/badge/Platform-PC%20%7C%20Console-blue)
![Status](https://img.shields.io/badge/Status-In%20development-orange)

![Gameplay: the brain in a jar dashes across the lab courtyard, pushes a power crate onto a floor plate and rolls through the door it opens](docs/media/gameplay.gif)

</div>

---

## About

Centuries ago, a visionary scientist set out to free humanity from fragile bodies by moving human brains into mechanical ones. He died before he could decode emotion. His company finished the work without it, and the result was a world of walking brains in metal suits, endless resource wars, and silence.

Now the lab has power again, and the scientist's preserved brain wakes up in a jar.

You explore the overgrown ruins, regain your lost senses (sight, hearing, smell), collect and swap robot parts, solve puzzles that gate every area, and read the logs left behind to learn what your invention did to the world.

## Screenshots

| | |
|---|---|
| ![The player below the ruined tower and its tanks](docs/media/yard.jpg) | ![The player pushing a glowing power crate towards the floor plate](docs/media/push.jpg) |
| ![The player in the opened doorway, with a glowing research log in the room behind](docs/media/door.jpg) | ![The player on the stone ledge above the courtyard](docs/media/ledge.jpg) |

Captured in Unity from the `LabCourtyard` scene. The art is generated low-poly geometry and will be replaced over time.

## Features

**Playable now**

- **Explore the lab courtyard:** walk, run and dash under a fixed, top-angled camera. Scenery that hides you fades away.
- **A block puzzle:** grab, push and pull a power crate onto a pressure plate to open the way forward.
- **Battery instead of health:** movement drains power. When it runs out, you respawn at the area's respawn point.
- **Robot parts:** find a first part and equip it.
- **No combat:** just thinking, exploring and managing power.

**Planned**

- **Metroidvania world:** areas that unlock through puzzles and abilities, with hidden places for completionists.
- **Part builds:** more parts to find and fit into a limited slot budget.
- **Four abilities:** the first is *Core Transfer*, which lets you possess other robots to solve puzzles.
- **Regained senses:** sight, hearing and smell each unlock a new layer of the game.
- **Story:** researcher logs and characters that tell how the world fell.

The game is single-player and offline, with no paywall.

## Status

Early development.

| Milestone | State |
|---|---|
| M1 Movement, battery, respawn and saving | Code complete, full play check pending |
| M1.5 Look development (`LabCourtyard`) | Playable, feel being tuned |
| M2 Parts and inventory | In progress |
| M3 Intro sequence and Preservation Room | In progress |
| M4 Gates, puzzles and logs | In progress |
| M5 to M7 Abilities, city, content and polish | Planned |

See [`docs/ROADMAP.md`](docs/ROADMAP.md) for the full plan.

## Tech

- **Engine:** Unity 6 with the Universal Render Pipeline
- **Language:** C#
- **Input:** Unity Input System
- **Camera:** third-person, fixed top-angled view
- **Target platforms:** PC and console

## Getting started

### Requirements
- Unity Hub and Unity 6 (see `ProjectSettings/ProjectVersion.txt` for the exact version)
- Git and Git LFS

### Run it
```bash
git lfs install
git clone https://github.com/Tron-xR/Over-Growth.git
```
1. Open the folder in Unity Hub (Add → select the project folder).
2. Open `Assets/Scenes/LabCourtyard.unity` and press **Play**.

### Controls

| Action | Keyboard | Gamepad |
|---|---|---|
| Move | WASD | Left stick |
| Run | Left Shift | Left stick press |
| Dash | Space | South button (A / Cross) |
| Interact, grab or release | E | Right shoulder |
| Throw | F | West button (X / Square) |
| Inventory | Tab | Select |

### Tests
Open Window → General → Test Runner, then choose **Run All** in both the EditMode and PlayMode tabs.

## Project structure

```
Assets/
  Scripts/      Core, Player, Parts, Abilities, Puzzle, World, Senses, UI, CameraRig, Editor
  Data/         ScriptableObjects (player stats, battery config, parts, input)
  Art/          Concepts, Materials, Models, Shaders, Textures
  Scenes/  Prefabs/  Audio/  Tests/
docs/           Design and engineering documents, README media
AGENTS.md       Instructions and workflow for AI coding agents
```

## Documentation

| Doc | Contents |
|---|---|
| [`docs/GDD.md`](docs/GDD.md) | Game design document |
| [`docs/STORY.md`](docs/STORY.md) | Lore, NPCs, opening sequence |
| [`docs/GAME_FLOW.md`](docs/GAME_FLOW.md) | Player flow and progression graphs |
| [`docs/SYSTEMS.md`](docs/SYSTEMS.md) | System specifications |
| [`docs/CONTENT.md`](docs/CONTENT.md) | Parts, abilities, areas, logs |
| [`docs/ART_STYLE.md`](docs/ART_STYLE.md) | Lighting, camera, post-processing, asset rules |
| [`docs/ROADMAP.md`](docs/ROADMAP.md) | Milestones |
| [`docs/SETUP.md`](docs/SETUP.md) | Environment setup checklist |

## Architecture at a glance

- **Progression gates are flags.** `GameState` stores string flags such as `ability.core_transfer`. Doors, abilities, senses and logs read flags and never reference each other directly.
- **Tuning is data.** Gameplay values live in ScriptableObjects under `Assets/Data`.
- **Systems talk through C# events,** with no singletons beyond `GameState` and `SaveSystem`.
- **Pure logic is testable.** Systems like `PartLoadout` are plain C# classes covered by EditMode tests.

## AI-assisted workflow

This project is developed with AI coding agents under a strict workflow: plan, implement, independent diff review, verification, documentation update, then commit. The rules live in [`AGENTS.md`](AGENTS.md). Every change is reviewed and tested by a human before it is merged.

## Contributing

This is a personal project and is not currently accepting code contributions. Bug reports and feedback are welcome through Issues.

## Credits

- Design, code and concept art: Tron ([@Tron-xR](https://github.com/Tron-xR))
- Third-party assets are listed with their licenses in [`docs/ASSET_LICENSES.md`](docs/ASSET_LICENSES.md).

## License

No license has been chosen for the code yet, so it is all rights reserved by default.
Game art, story, characters and audio: all rights reserved unless stated otherwise.
