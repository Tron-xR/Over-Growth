# Content tables (fill in)
## Areas
| id | name | gate | unlocks |
|---|---|---|---|
| room | Preservation Room | start | access card + mobility device |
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
| Grab-and-move block | greybox cube | E snaps player into a push stance; movement turns the upright block with the player and moves the pair together; E releases | `BlockConfig` |

## Logs
| id | author | text | location |
|---|---|---|---|

## Open questions
- Engine confirmed Unity? (scaffold assumes Unity URP)
- Brief says goal = laboratory door; GDD mentions city/markets — confirm map layout.
- Role of the cat NPC.
- Abilities 2–4.
- Game title.
