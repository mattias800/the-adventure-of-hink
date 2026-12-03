# Act 2: the road south

Design for the levels after the village escape (issue #1). This is a proposal; change anything.

## Story

Picks up from `journey.txt`:

6. The attack starts; Hink escapes through the well into the underground.
7. **The dash** is found in the underground (already in the game). The tunnel comes out under the
   western windmill.
8. **On the world map**, Hink looks back at the burning village (smoke over it) and decides to get
   help at **the old fort**, south across the river. (Done: #7.)
9. **The broken bridge** (new level, implemented). The attackers burned the bridge over the river.
   It's far too wide to jump, even with the dash, so Hink climbs down into the gorge, crosses the
   river on the old piers and climbs the cliff on the far side, up to the fort.
10. **The fort is silent.** The gate is shut and nobody answers. Where did the soldiers go? Hink
    has to find another way in. (End of the current content.)
11. *Planned:* **The old fort** (next level). Hink gets in through the walls, finds the fort
    abandoned and signs of a fight, and in the armory finds **the boomerang** (see `ideas.txt`).
    The fort's gates and lifts are opened with switches hit by the boomerang.
12. *Planned:* From the fort's lookout Hink sees where the attackers came from: the caves in the
    mountains in the north-east of the world map. That is act 3.

Nothing here names who the attackers are; the enemy scenes are called lizardfolk, but the story
hasn't said so yet.

## World map

- The river south of the village is solid on the map and the bridge is blocked (it always was),
  so the south bank is only reached through the level. Two portals sit on the bridge, one on each
  bank: `BrokenBridgeNorthPortal` and `BrokenBridgeSouthPortal` (stage `BrokenBridge`).
- The fort is the two towers and wall just south of the bridge. It isn't a portal yet: the old
  fort level will add one at the gap between the towers.

## Level: the broken bridge

`world/world_01/left/broken_bridge/`. Platform01 tileset, painted forest background,
music `HinkTheGame`. A cross-section of the gorge, 200 × 59 tiles (x 0 to 199, y -36 to 22): down
the north cliff, across the river, up the south cliff to the fort. Five rooms, each one screen
except the two-screen climb.

The first version (four flat rooms of long dash gaps) was dull: the owner asked for Celeste-like
quality. What this version aims for:

- **One idea per room, introduced safely, then tested.** The crumbling planks first appear where
  falling is harmless (room 1), and only later over the river (room 2).
- **Readable rules.** Grass is climbable, masonry (dark bricks: piers, the fort's old retaining
  walls in the cliff) is not. The river kills.
- **Up and down, not only sideways.** Descend, cross, climb: the climb is the climax.
- **Short retries.** A checkpoint at the start of every room, and one halfway up the climb.
  Crumbled planks come back when Hink respawns.
- **Optional, harder detours.** Two emeralds, each off the main path.
- **Playable both ways.** Hink can arrive from the south portal (the fort) and walk back north.

| Room | Idea | Layout |
|---|---|---|
| 1. The bridgehead | Story; crumbling planks, safely | The north bank road ends at the burned bridge. Hink comments on it. The charred middle of the deck crumbles under him and drops him on the shoulder of the cliff, the way down to the river. |
| 2. The piers | First dash over the river; planks that fall | From the bank, a 14-tile gap to the first pier needs the dash. Then two crumbling planks over the river, hopped in rhythm, to the next pier. |
| 3. Bats over the river | Bounce, double jump, dash | Two jumpy bats 15 tiles apart over the river, then the south end of the bridge. Emerald: on a burned piece of deck high above the first bat, reached with a bounce, a double jump and an up-dash (stakes under it, so come in from the side). |
| 4. The south cliff | Climb, let go, dash up, grab again | Two screens tall. Grass faces broken by masonry bands that can't be climbed: climb to the band, let go, dash up and grab the grass above (grabbing gives the dash back). A ledge with a checkpoint halfway. The last face is masonry with grass only at the top: jump, double jump, dash up and grab it. Emerald: on a rock pillar left of the cliff, reached by wall jumping off the cliff and dashing to it, then climbing it in two goes with a rest on a one-tile notch. |
| 5. The fort | Story | The fort on the plateau, gate shut. The cutscene, then the south portal. |

The tiles are painted from `broken_bridge_map.txt` with the tile tool (`map:0,-36:...;save_all`;
see `tools/README.md` for the characters, including decorations and masonry). The planks, bats,
water, emeralds and checkpoints are nodes in the scene. Playtests:
`broken_bridge_crossing.route` plays the level from start to end, `broken_bridge_needs_dash.route`
proves the dash gaps and masonry bands can't be passed without the dash, `broken_bridge_reverse.route`
walks back from the fort to the north bank, `broken_bridge_emeralds.route` collects both emeralds,
and `broken_bridge_portals.route` checks the world map portals.

### Movement numbers used

Measured with the playtest bot (flat ground, Hink standing still before the jump):

- Jump + double jump: about 83 px. With a run-up, coyote time and Hink's width, about 100 px edge
  to edge. So a gap that should need the dash is at least 13 tiles (104 px), better 15.
- Jump + double jump + dash: about 128 px from standing, about 145 px edge to edge.
- Dash: 40 px in 0.1 s, in the air only. Refilled by landing, a ground or wall jump, grabbing a
  wall, a jump pad or a bat.
- Height: jump 19 px, with the double jump about 32 px, and with an upward dash at the top about
  90 px. Jump plus an up-dash alone clears the 56 px step.
- Bat to bat (a bounce is a full ground jump): about 93 px without the dash, about 125 px with it.
  The dash direction is the direction held when the dash starts.

## Ideas for later rooms

From `ideas.txt`, fitting the fort: barriers you must dash through (spend the dash), platforms on
a timer, boomerang switches that open gates, a boomerang that must hit a switch on its way back,
pushable crates in the armory.
