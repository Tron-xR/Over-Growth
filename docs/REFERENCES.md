# References and feel targets

Inspirations: Death's Door (camera, movement feel, hub/door progression, shortcuts) and Little Nightmares (tactile object interaction, vulnerability, atmosphere, environmental storytelling).
We take their feel, not their genre: this game is non-combat.

## Camera and movement (Death's Door)
- Fixed angled camera, no rotation; keep the character's silhouette readable at all times.
- Movement is responsive and tight: near-instant acceleration, short ease-out, no slide. Dash is short and decisive.
- Camera follows with slight smoothing; never lets the player lose the character at walls or edges.
- Interactions have a clear prompt, a clear state, and instant feedback.

## Progression (Death's Door)
- Hub-like world: doors and shortcuts open with abilities or items and loop back to known areas.
- Checkpoints are visible, diegetic objects (our respawn points / old man), not menus.
- Every gate states what it needs (a visible hint), never a silent block.

## Tactile interaction (Little Nightmares)
- Objects have weight. Heavier = slower to move, a visible strain in movement speed, a sound.
- The character is small and vulnerable relative to the world; interactions feel physical, not floaty.
- Gripping and dragging use a fixed grip pose and locked facing; the block follows the player's world-space movement at a fixed offset, with no orbit or rotation. Carrying slows the player.
- Puzzle objects slide, never tip or tumble (rotation locked); throwing and dropping always land on the ground.
- Every interaction can be recovered from: dropped or stuck objects respawn to a start position.

## Atmosphere (both)
- Strong silhouettes, restrained palette, one warm light source against cool shadow, shallow depth of field.
- Small environmental details tell the story (logs, overgrowth, the old man's lamp); no exposition dumps.
- Quiet audio bed with sparse, readable sound cues for interactions.

## Mapping to our systems
| Feel target | Our system |
|---|---|
| Heavier object = slower | PushPullForce (parts) vs object mass |
| Visible checkpoints | RespawnPoint, old man NPC |
| Abilities open shortcuts | GameState flags + PuzzleGate |
| Vulnerable, non-combat | Battery as the only pressure |
| Readable gates | Interactable prompt + DialogueRunner thought line |

## Open design questions
- Free world-space dragging is the default grip behavior; keep the player and block in a fixed, upright pair. Optional AxisLocked and world-axis rail settings support constrained puzzles.
- Grid snap on release is optional through `PushableConfig.snapToGrid` for pressure-plate puzzles.

## Study list (mechanics to learn from; study, do not copy code or assets)

### Games
| Game | What to study | Our system |
|---|---|---|
| Inside / Limbo | Weighty crate push/drag; mind-controlling bodies to solve puzzles | Grab-and-move block; Core Transfer (ability 1) |
| Little Nightmares 1 and 2 | Grip pose, drag speed, carry slowdown, recoverable objects | Grab, carry, throw feel |
| Death's Door | Fixed camera, tight movement, lamp checkpoints, shortcut doors | Camera, RespawnPoint, PuzzleGate |
| Tunic | Fixed isometric camera, ability-gated map, secrets, lore as collectible pages | Logs, shiny items, hidden areas |
| Animal Well | Non-combat Metroidvania built on puzzles and secrets | Overall structure (no combat) |
| Stray | Calm ruined robot city, cat, quiet melancholic mood | Old man, cat NPC, lab atmosphere |
| Hob | Near-silent post-apocalyptic world, ability gating, mechanical arm | Parts, calm exploration |
| Machinarium | Robot protagonist whose body changes for puzzles | Part swapping, puzzle design |
| Link's Awakening (remake) | Block-push dungeon design | Pressure plates, block puzzles |
| R.E.P.O. / Teardown | Physics grabbing where heavy objects are harder to move | Weight vs PushPullForce design |

### Repos and resources
| Resource | Use | Notes |
|---|---|---|
| Unity Open Project 1 ("Chop Chop"), UnityTechnologies/open-project-1 | Architecture reference: ScriptableObject event channels, dialogue, interaction, inventory, quests, scene management | Official Unity open project; check its license before reusing code |
| Punky12868/Unity-Advanced-Grab-System | Physics grab where heavier objects are harder to move | First-person and physics-driven; license not confirmed, so reference only |
| Yarn Spinner for Unity / ink (inkle) | Dialogue and branching text if DialogueRunner outgrows itself | Not verified in search; check license and Unity 6 support |
| Unity ProBuilder (official package) | Greyboxing lab and city rooms | Ask before adding packages |
| Unity Starter Assets, Third Person (official) | Controller and animation ideas only | Camera differs from our fixed camera |

### Rules for using references
- Read a repo to learn structure, then re-implement against AGENTS.md conventions (GameState flags, ScriptableObject tuning, events, no new packages).
- Check each license before reuse (MIT/Apache fine; GPL can force the project open; no license means no reuse).
- Agent prompt pattern: "Study <mechanic>. Propose how to adapt it to our architecture. Do not copy code. Phase 1 proposal only; wait for approval."
