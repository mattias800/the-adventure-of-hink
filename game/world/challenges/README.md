# Challenge rooms

A chapter of single-screen movement challenges, in the spirit of Celeste: each room is one small
problem, you start at its entrance, and leaving it is the goal. No story and no art, only level
design. Fourteen rooms, played in a row, from the first steps to a summit with a flag.

## Playing

Open `world/challenges/challenge_rooms.tscn` in the editor and press **F6** (run current scene), or:

```sh
Godot --path game res://world/challenges/challenge_rooms.tscn
```

- You start in room 1 with every skill except the dash, which you get from room 4 (Leap) on.
- **Tab** skips to the next room, **Shift+Tab** goes back one.
- Dying puts you back at the entrance of the room, and everything in the room resets.
- The room's name shows when you enter it, the timer runs in the corner, and the flag at the end
  shows your time, deaths and toughest room.
- No save slot is used: nothing you do here touches your saves.

## The rooms

Celeste ideas used throughout: a mechanic is first shown where failing is safe (a pit you can climb
out of, a floor under the gap), then made dangerous, then combined with what came before. Rooms are
short so dying is cheap. Where a wall must not be climbed it is carved stone (or masonry), which
looks different from grass. Optional routes are fine: more than one solution is good.

| # | Room | The idea |
|---|---|---|
| 1 | First Steps | A step that needs the double jump, then a spike pit. |
| 2 | Grip | The plateau under the exit is stone and can't be climbed. Climb the grass pillar instead. |
| 3 | Chimney | A tall shaft. Stone bands switch sides, so you wall jump across to the other wall, resting on bridges between. |
| 4 | Leap | The dash: a pit too wide to jump (falling in is safe), then an up-dash over spikes to a stone ledge. |
| 5 | Masonry | Climb grass up to a masonry band you can't hold. Let go, dash up, grab the grass above (a grab gives the dash back). |
| 6 | Crystal | Crystals give the dash back in mid-air. A gap too wide for one dash (with a safe floor), then up over spikes. |
| 7 | Crystal Climb | Nothing but stone and spikes: up a staircase of crystals, dash after dash. |
| 8 | Crumble | Planks break soon after you land, and spikes in the ceiling keep the hops low. |
| 9 | Bats | Bounce up a staircase of bats over spikes. Each bounce gives back the double jump and the dash. |
| 10 | Errands | A gate opens when both switches are lit: one on a stone shelf behind you, one hanging over spikes. |
| 11 | Flip | Every dash swaps red and blue blocks. Dash through a red wall, then a blue one, then both with a crystal between. |
| 12 | Swap | Red and blue platforms over spikes: jump toward the ghost, dash, land on it. |
| 13 | Flip Climb | Jump up through the ghost platform above you, then dash so it turns solid under you. |
| 14 | Summit | Crumbling planks, a blue platform, a bat, and a red platform that is only solid after your second dash. Then the flag. |

## Mechanics (in `entities/challenge/`, drawn in code)

- **Dash crystal** (`DashCrystal`): gives back the dash (and climbing stamina) when touched in the
  air with the dash used. Grows back after 2.5 s.
- **Flip blocks** (`FlipBlock`): red ones start solid, blue ones start as ghosts; every dash swaps
  them. A block that turns solid while Hink is inside it waits until he's out. They can't be
  climbed. They reset when you die or enter a new room.
- **Switches and gate** (`TouchSwitch`, `SwitchGate`): the gate opens for good when every switch
  in the same room is lit. Dying before that turns the switches off.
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
`r` red block, `u` blue block (runs of cells become one block), `k` switch, `g` gate, `E` the flag.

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
checkpoint to its exit, and `unreachable` checks that prove the room's mechanic is needed (for
example, that the summit's red platform can't be reached without the second dash). Routes use
absolute positions, so changing a room's entry or exit moves every later room: rerun
`build.py --dry` and update the routes after it.
