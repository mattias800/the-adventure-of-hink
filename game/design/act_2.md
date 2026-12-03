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
   It's too far to jump, but with the dash Hink can cross. On the far side he reaches the fort.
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
music `HinkTheGame`. 200 × 23 tiles, four rooms, left (north bank) to right (fort). Every room is
built around one idea, and every gap that needs the dash is proven to need it by a playtest:
`tools/playtest/routes/broken_bridge_needs_dash.route` searches each gap without the dash, and
`broken_bridge_crossing.route` plays the level from start to end with it.

| Room | Idea | Layout |
|---|---|---|
| 1. The burned bridge | First dash: across a gap | Bridge stubs with a 15-tile (120 px) gap over spikes. Hink comments on it the first time. |
| 2. The stone piers | Dash, land, repeat: landing refills the dash | Two piers of the old bridge, each 13 tiles away and 2 tiles higher, then a 15-tile gap to the next ledge. The piers are carved stone, so you can't grab their sides to skip a dash. |
| 3. Bats over the river | Bouncing on a bat refills the dash | Three jumpy bats 15 tiles (120 px) apart over spikes: bounce, double jump at the top, dash onto the next bat. |
| 4. The fort | Dash up | A 7-tile (56 px) step of carved stone: not climbable, too high to jump. Then the fort, where the act ends. |

The tiles are painted from `broken_bridge_map.txt` (`#` ground, `b` bridge, `S` stone, `^` spikes)
with the tile tool: `erase` the area, then `map:0,0:res://world/world_01/left/broken_bridge/broken_bridge_map.txt;save_all`.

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
