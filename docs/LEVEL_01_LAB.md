# Level 1: Escape the Lab

Status: design draft, not built. Playtime target: 45 to 60 minutes for a first run.

**Goal:** wake at the bottom of a buried laboratory and get out.
**Promise to the player:** every floor shows something new, and the last door opens onto a world far bigger than the lab.

## Map and concept sketches
![Floor-by-floor map of the level with the numbered route](concepts/level_01_map.png)

![Six concept sketches, one for each main moment of the level](concepts/level_01_concept.jpg)

Both are rough guides. Room sizes, object counts and details are not final.

## Story rules for this level
The wider story is still open, so this level asks questions and answers none.
- The player learns only this: I am a brain in a jar, I worked here, everyone is gone, and someone woke me recently.
- Never name or explain who woke the player. Show traces only.
- Working idea, not decided: an old friend woke the player and has a hidden aim. No clue may depend on it.

## Look
- Underground: cold, dark and damp. Teal marks power and things the player can use. Roots and water come in from above.
- Every floor mixes three things: something ordinary (a mug, a child's drawing), something colossal (a machine too big for its room), and cables that all run the same way.
- Light grows from floor to floor: one lamp, then flickering tubes, full power, and finally foggy daylight.
- The camera looks down, so huge things are shown as ground, shadows and parts crossing the room. The horizon appears once, at the very end.

## Route
```
SURFACE   Courtyard -----> Overlook (end)
             ^
B1        Machine Bay      become the machine that hunted you
             ^
B2        Power Floor      hide from it, restore power
             ^        \
B3        Ward         \   first upgrade, heavy objects
             ^          \
B4        Cold Storage <-+ lift shortcut, back to your own jar
          (start)
```
The player climbs the whole time, with one return to the start.

## The Custodian
A maintenance machine as tall as a room. It still does its rounds and puts lost patients back in their jars. It is not evil. It thinks it is helping.
- It carries a lamp. Standing in the light fills a short warning, then it picks the player up.
- **Caught:** the screen fades and the player wakes in the nearest jar rack on that floor. Nothing else is lost. There is no damage and no fighting.
- **Avoid it:** stay behind solid objects, push cover into place, or dash between shadows.
- On B2 it is slow and nearly out of power. Restoring the power also wakes it fully.
- On B1 the player takes control of it.

## Floors

### B4 Cold Storage (about 8 minutes): "Where am I?"
| Step | What happens | Teaches |
|---|---|---|
| 1 | Black screen. "Power restored." Thoughts, then sight returns. | |
| 2 | Forty jars in rows. Only the player's is lit. Fresh tracks in the dust lead to it and away. | Look around |
| 3 | Find the wheel base and the access card. | Move, interact |
| 4 | The thoughts expect a cheering crowd. The door opens on the Welcome Hall. | |
| 5 | A rotten banner says "WELCOME BACK, DOCTOR". Empty suits fill every seat, facing the stage. The music drops out. | |

**Hook:** they were all waiting for you, and nobody came.

### B3 Ward (about 12 minutes): "What did we do here?"
| Puzzle | Solution | Teaches |
|---|---|---|
| Bed on a plate | Push a light bed onto the floor plate. | Grip, push |
| Bed in an alcove | The bed can only come out one way: pull it, go round, then push it onto the plate. | Pull |
| Blocked corridor | A conversion machine is too heavy. Search the side room for the Ward Arm, equip it, and push the machine aside. | Parts, slots, battery cost |

**Reward:** the Ward Arm, the first real upgrade, and the lift shortcut down to B4.

**Grey-box:** `Assets/Scenes/LabWard.unity`, rebuilt with **Game > Setup > Build Lab Ward**. It has every puzzle on this floor. Charging docks, the stairs to B2 and a working lift are not built yet; touching the glowing cube on the lift pad only sets `door.lab_lift_b4`.

![B3 Ward grey-box, seen from above](concepts/level_01_b3_greybox.jpg)
**Hook:** something huge walks across the floor above. Dust falls and the lights swing.

### B2 Power Floor (about 15 minutes): "Something else is awake"
The lift to B1 needs three power cells.
| Cell | Solution | Teaches |
|---|---|---|
| A | Cross the Custodian's round, using pillars as cover. | Hide, dash |
| B | The cell's room has a railing the player cannot cross while carrying. Throw the cell over, then walk round to collect it. Push a cabinet for cover on the way back. | Throw, combining tools |
| C | There is no third cell on this floor. Every cable leads down. The last cell is the one running the player's own jar on B4. | Return with new knowledge |

**Main moment:** the player takes the lift down and pulls the cell from their own jar. Its light goes out, and the other 39 jars stay dark around it. There is no safe place to go back to.
**Hook:** with the third cell in, light races up through the building, floor by floor. Then the Custodian stands up straight and turns its lamp on the player.

### B1 Machine Bay (about 12 minutes): "Become it"
| Step | What happens | Teaches |
|---|---|---|
| 1 | A short hide and dash run through the bay. The Custodian is fast now. | Pressure |
| 2 | In a sealed side room, the player finds the Core Transfer device. | New ability |
| 3 | Move into a small porter robot, drive it through a low gap, and press the switch that opens the room. | Ability practice |
| 4 | Wait for the Custodian to pass close by, then move into it. | The chaser becomes the tool |
| 5 | Walk through the bay as the giant. Tear open the gate that no one else could move. | Payoff |

**Hook:** from inside, the player reads its task list: the same round, every night, for centuries.

### Surface: Courtyard and Overlook (about 6 minutes): "How big is this world?"
- The courtyard is a rest: daylight, fog, plants and no threat. It uses the block, plate and door puzzle that already exists in `LabCourtyard`.
- The path ends at a cliff. For the only time in the level, the camera pulls back and rises to show the horizon.
- Three places can be seen, all reachable later: a dead **city** with one lit window, a **highway** of parked cars that runs under a fallen war machine, and a **coast** where ships as large as towns have run aground.
- A small lamp is moving away down the road. The title appears.

## Battery
Tuned values give about 200 seconds of walking or 110 seconds of running on a full battery, so this level cannot work without charging.
- Every floor has at least two charging docks, and there is one before each main puzzle.
- No required trip between docks should use more than 60% of a battery, measured with the Ward Arm equipped.

## Safety against dead ends
- Blocks can always be pulled as well as pushed, and never start against two walls.
- Plates stay pressed, and opened doors stay open.
- A power cell that falls out of the level returns to its start.
- Once placed, a power cell stays placed, and its socket is saved.
- The player can leave every room again after saving and reloading in it.

## Progression flags
`item.mobility_device`, `item.access_card`, `door.room_exit`, `puzzle.ward_bed_1`, `puzzle.ward_bed_2`, `part.owned.ward_arm`, `door.lab_lift_b4`, `power.cell_a`, `power.cell_b`, `power.cell_c`, `ability.core_transfer`, `door.bay_gate`, `puzzle.courtyard_plate`, `door.courtyard_exit`, `level.lab_complete`

## What exists and what is new
| Need | State |
|---|---|
| Move, dash, push, pull, carry, throw, plates, doors, battery, saving | Working |
| Intro text, sight fade, room pickups | Code exists, needs a playtest |
| Inventory and equipping | Code exists, needs a playtest in a level |
| Ward Arm | New `PartData` only. Suggested: 2 of 4 slots, push force 1.3, drain 1.4. The heavy block (mass 3.2) needs a force of at least 1.12. |
| Charging dock | New, small. `Battery.Refill` exists. |
| Power cell socket | New, small |
| Lift between floors | New, small. Uses the existing teleport and fade. |
| Logs that show text | New, small. Today a log only sets a flag. |
| Core Transfer | First version exists but is in no scene. Needs collision, camera follow, and range and time moved to a data asset. |
| Custodian (round, lamp, catch) | New, the largest piece |
| Overlook camera | New, small |

## Build order
Each stage ends with something playable. Use plain shapes until stage 4 feels good.
1. **B4 and B3** in one grey-box scene, with charging docks and the Ward Arm.
2. **B2 without the Custodian:** sockets, cells, the lift and the return to the jar.
3. **The Custodian** on B2.
4. **B1:** Core Transfer, the porter and the gate.
5. **Surface:** join the courtyard, then build the overlook.
6. Art, sound and logs, floor by floor.

## Playtest questions
- Did the player pull their own cell without being told?
- Did being caught feel tense, or only slow?
- Did they want to keep playing when the horizon appeared, and which of the three places did they want to visit first?
