# Content tables (fill in)
## Areas
| id | name | gate | unlocks |
|---|---|---|---|
| room | Preservation Room | start | access card + mobility device |
| courtyard | Lab Courtyard | none (open the scene directly) | research log behind the plate door |
| lab | Ruined Lab | access card | logs, ability 1 |
| city | City | TBD | old man, scavenger |
| ... | ... | ... | ... |

## Parts
| id | category | slots | speed | push/pull | drain | where |
|---|---|---|---|---|---|---|
| wheel_base | locomotion | 1 | 1.0 | 1.0 | 1.0 | start |
| legs_g7 | locomotion | 3 | 1.4 | 1.2 | 1.6 | scavenger (final upgrade) |

## Abilities
| # | id | description | area |
|---|---|---|---|
| 1 | core_transfer | possess other robots briefly | TBD |
| 2 | TBD | | |
| 3 | TBD | | |
| 4 | TBD | | |

## Interactable props
| type | example | interaction | tuning |
|---|---|---|---|
| Carryable | canister / ball | E pick up and drop; F throw | `CarryConfig` |
| Push/pull block | greybox cube | Press E / Right Shoulder once to snap to the nearest local face and grip; press again to release. World-space X/Z input translates the player and block together at a fixed offset; no orbit or rotation | `PushableConfig` |

`PushPullTestRoom` contains light and heavy kinematic/physics-driven comparisons: 0.8 kg blocks at 1×1×1 and 3.2 kg blocks at 1.5×1×1.5. All four use the Pushable layer and have separate `PushableConfig` assets.

## Logs
| id | author | text | location |
|---|---|---|---|

## Open questions
- Engine confirmed Unity? (scaffold assumes Unity URP)
- Brief says goal = laboratory door; GDD mentions city/markets — confirm map layout.
- Role of the cat NPC.
- Abilities 2–4.
- Game title.
