# Challenge rooms

A chapter of single-screen movement challenges, in the spirit of Celeste: each room is a small
problem of a few steps, you start at its entrance, and leaving it is the goal. No story and no art,
only level design. Eleven rooms, played in a row, from the first steps to a summit with a flag.

## Playing

Open `world/challenges/challenge_rooms.tscn` in the editor and press **F6** (run current scene), or:

```sh
Godot --path game res://world/challenges/challenge_rooms.tscn
```

- You start in room 1 with every skill except the dash, which you get from room 4 (Dash) on.
  Room 7 (Zip) takes it away again.
- **Tab** skips to the next room, **Shift+Tab** goes back one.
- Dying puts you back at the entrance of the room, and everything in the room resets.
- The room's name shows when you enter it, the timer and the berries you hold run in the corner, and
  the flag at the end shows your time, deaths, toughest room and berries.
- Berries are optional, on harder side routes. One you touch follows you, and dying before you leave
  the room loses it.
- No save slot is used: nothing you do here touches your saves.

## The rooms

Celeste ideas used throughout: a mechanic is first shown where failing is safe (a pit you can climb
out of, a floor under the gap), then made dangerous, then combined with what came before. From room 4
on, every room has several steps and uses the whole screen: the way through snakes up, across and
back, and rooms are entered and left on different sides. Rooms are short so dying is cheap. Where a
wall must not be climbed it is carved stone (or masonry), which looks different from grass.

| # | Room | The idea |
|---|---|---|
| 1 | First Steps | A step that needs the double jump, then a spike pit. |
| 2 | Grip | The plateau under the exit is stone and can't be climbed. Climb the grass pillar instead. |
| 3 | Chimney | A tall shaft. Stone bands switch sides, so you wall jump across to the other wall, resting on bridges between. |
| 4 | Dash | A pit too wide to jump under a low ceiling (falling in is safe), then a grass wall over spikes with a masonry band: climb to it, let go, dash up, grab above. A berry behind the pillar at the top. |
| 5 | Crystals | Three floors in an S. A crystal gives a second dash over spikes; then dash, crystal, dash to a wall; then two crystals back across the top. |
| 6 | Crumble | Down a staircase of crumbling planks under a hanging wall, then a bat: only its bounce gets you over the spiked pillar in front of the exit. |
| 7 | Zip | No dash. Zip movers carry you across the spikes and up a shaft; jump off the last one while it rises, or the exit is out of reach. |
| 8 | Falling | Hop up a staircase of falling blocks before each one drops, dash to one more and ride it down under a hanging wall. |
| 9 | Starry | Dash through a starry door, then through a floating block and up through the one in the ceiling, under the exit. |
| 10 | Flip | Two switches open the gate: one past red and blue blocks over spikes, one at the far end of the top. Coming back, the colours have swapped. |
| 11 | Summit | Crumbling planks, a starry block in a wall, a crystal, a falling block, and the flag. |

## Mechanics (in `entities/challenge/`, drawn in code)

- **Dash crystal** (`DashCrystal`): gives back the dash (and climbing stamina) when touched in the
  air with the dash used. Grows back after 2.5 s.
- **Flip blocks** (`FlipBlock`): red ones start solid, blue ones start as ghosts; every dash swaps
  them. A block that turns solid while Hink is inside it waits until he's out. They can't be
  climbed. They reset when you die or enter a new room.
- **Switches and gate** (`TouchSwitch`, `SwitchGate`): the gate opens for good when every switch
  in the same room is lit. Dying before that turns the switches off.
- **Zip mover** (`ZipMover`): stand on it and it shoots to the end of its track, stops with a
  jolt, waits and crawls back. A jump off it while it moves keeps its speed.
- **Falling block** (`FallingBlock`): shakes when you stand on it, then falls until it lands on
  ground or spikes, where it stays as a platform. Back in place when you die.
- **Starry block** (`DashBlock`): solid, but a dash carries you straight through it, and you come out
  with the dash back. Coming out against something solid, you are stuck and die.
- **Berry** (`Berry`): optional collectible.
- **Goal flag** (`GoalFlag`): the end of the chapter.
- Also used: crumbling planks, jumpy bats, spikes, stone and masonry tiles.

## Editing rooms

Each room is an ASCII map in `rooms/NN_name.txt`, played in file name order. Lines starting with
`;` are settings:

```
; title: Grip            shown when you enter the room
; entry: left 12         side (left, right, top, bottom) and the first row/column of the 3-cell opening
; exit: right 6          the last room has no exit
; no_dash                the dash is off in this room
```

Characters: `#` ground (climbable), `S` stone (not climbable), `M` masonry (not climbable), `b`
bridge (one-way), `^ v < >` spikes, `@` the room's checkpoint (exactly one, at the entrance, in the
cell Hink stands in), `c` crystal, `=` crumbling planks (a run is one plank), `w` bat, `j` jump pad,
`r` red block, `u` blue block, `F` falling block, `D` starry block (runs of cells become one block),
`z` zip mover and `Z` the end of its track (the same size, in the same row or column), `k` switch,
`g` gate, `*` berry, `E` the flag.

Things learnt while building them:
- Spikes kill through a 6×6 box in the middle of the tile. Spikes level with a floor you stand on,
  right next to it, kill on takeoff: put them a row lower than the floor beside them.
- The owner found the hardness in tight spike margins frustrating, not fun (room 5's top floor had
  four rows of air between spikes and ceiling). Make the maneuver the challenge: give a dash
  corridor over spikes at least five rows of air, and keep the spikes a row below the ledges.
- Leave at least two tiles for any passage Hink climbs or falls through: one tile is exactly his
  width, and he gets stuck on its corners.
- A horizontal dash carries only about 50 px, so crystals in a chain sit 6 or 7 tiles apart.
- Bats kill from below and from the side: put them where Hink comes down onto them.

Rooms are 40×23 cells (one screen); taller or wider rooms scroll. The builder places each room so its
entry lines up with the previous room's exit, and checks that the openings are open and rooms don't
overlap. After editing, rebuild (from `game/`):

```sh
GODOT=/path/to/Godot python3 tools/challenge_rooms/build.py --paint
```

It rewrites `challenge_rooms.tscn` and `challenge_rooms_map.txt`, so don't edit those by hand.
`--dry` only checks and prints where each room is (its top-left cell and pixel position), which you
need for playtest routes.

## Playtests

Every room has a route in `tools/playtest/routes/challenge_NN_*.route` that plays it from its
checkpoint to its exit, with `unreachable` checks where a skip must stay closed. Routes start with
`origin Rooms/RoomNN`, so their positions count from the room's top-left corner, and `@col,row` is
the cell where Hink stands: they stay valid when earlier rooms move.

To prove an object is needed (the crystal in room 5, the bat in room 6), remove it from the room
map, rebuild, run an `unreachable` check, and put it back.
