# Dev tools

Command-line tools for building and checking levels. They run in the real game (same
scenes, autoloads and physics), but are not part of it. Paths below are relative to `game/`.
`Godot` means the Godot .NET editor binary (on Windows, use the `_console.exe` to see output).

## Playtest bot (`tools/playtest/`)

Plays a level with scripted input and checks the result: automated gameplay tests.

```sh
GODOT=/path/to/Godot tools/playtest/run_routes.sh            # run every route
GODOT=/path/to/Godot tools/playtest/run_routes.sh forest     # routes whose name contains "forest"
Godot --headless --fixed-fps 60 --path . res://tools/playtest/playtest_runner.tscn -- route=res://tools/playtest/routes/NAME.route [verbose=1]
```

`--fixed-fps 60` makes every frame exactly 1/60 s, so runs are deterministic and run as fast as
the machine allows. A route passes when every check passes and the player never dies (unless
`allow_death`). Saves are never touched: no save slot is selected.

### Route files

One command per line, `#` starts a comment.

Setup (anywhere in the file):

| Line | Meaning |
|---|---|
| `level res://...tscn` | Level to load. |
| `portal Name` | Portal to enter at (default `StartPortal`). |
| `spawn x,y` / `spawn Path/To/Node` / `spawn PortalName` | Move the player there once the level is running (a `Checkpoint` also becomes the respawn point; a portal named anywhere in the scene puts him at its spawn point). Only once per route: use `teleport` later on. |
| `skills double_jump wall_jump climb dash boomerang` / `skills all` | Skills to have (`all` is the four movement skills, not the boomerang). Hold `throw` to throw the boomerang. |
| `chapters old_fort interlude` | These chapters count as done (`ChaptersState`), so their map portals show and story moments are past. |
| `state WorldState.HometownState.WellIsOpen true` | Set a `BooleanState` in the game state before the level loads. |
| `allow_death` | Don't fail when the player dies. |
| `origin Path/To/Node` | Positions in the route count from this node: the top-left corner of its rectangle collision shape (a room), or its position. Positions in logs are printed the same way. Keeps a room's route valid when the rooms before it move. |

Commands (run in order):

| Command | Meaning |
|---|---|
| `reach x,y [r=6] [nograb] [dash]` | **Search** for a maneuver from where the player stands that lands within `r` px of x,y (player origin, about 4 px above the feet). Tries run-up distances, jump heights, double-jump timings, steering delays, grabbing/climbing walls and (with `dash`) dashes, each from the same start, in the real game. Fails if nothing works. |
| `unreachable x,y [r=6] ...` | The same search, but passes only if **nothing** reaches the spot. Use it to prove that a skip is closed. |
| `hold ACTIONS N` | Hold actions for N frames (`Ns` for seconds). Actions: `left right up down jump dash grab interact` or any input action, joined with `+`. `none` releases everything. |
| `hold ACTIONS until COND... [max N]` | Hold until all conditions are true. |
| `tap ACTION` | Press for one frame. |
| `wait N` / `waituntil COND... [max N]` | Wait with no input. |
| `expect COND...` | Check conditions now. |
| `dialogue [max N]` | Click through dialogue until none has shown for 1.5 s and the player can move. |
| `teleport x,y` | Move the player. |
| `log`, `trace N` | Print position, velocity and movement state (every other frame for `trace`). |
| `shot NAME` | Save a screenshot (needs a window and `out=DIR`). |

Positions (`x,y` in `spawn`, `teleport`, `reach`, `unreachable` and `near=`) can also be written
`@col,row`: the centre of that tile cell, which is where Hink stands when the cell just above a floor.
With `origin`, both forms and the `x`/`y` conditions are relative to it.

Conditions: `x<N x>N y<=N vx>N vy<N`, `floor`, `wall`, `enabled`, `alive`, `state=GrabbingWall`,
`near=x,y,r`, `at=PortalName` (within 12 px of where that portal puts Hink, ignoring `origin`: use it to check where a chapter's exit lands on the world map), `checkpoint=./Rooms/Room/Checkpoint`, `gone=Path/To/Node` (collected or freed), `visible=Path/To/Node`,
`skill=dash`, `scene=res://...tscn`, `music=VillageAttack` (the track the music manager plays),
`flag=WorldState.HometownState.WellIsOpen` (a game state
`BooleanState` is true), `said=Some_words` (a dialogue line shown during a `dialogue` command
contained the words; underscores are spaces; `verbose=1` prints every line; a collected emerald
says `said=shiny`, its node isn't freed). Prefix any
condition with `!` to negate it (`!visible=WorldMap/VillageSmoke`).

`.dialogue` files are compiled when Godot imports them, not when a scene runs: after editing one,
run `Godot --headless --import --path .` before playtesting, or the old text is used.

The search starts each attempt by teleporting the player back and setting it idle, calling
`ResetState()` on group `reset_on_respawn` and then `RestoreSearchState()` on group `search_state`
(state saved when the search started, such as which flip blocks are solid and which switches are lit).
It can't test things that depend on other moving objects' timing. A `reach` finds *one* single maneuver
(one ground jump plus double jump, grab or dash): chain several `reach` lines for longer paths.
When the double jump or dash comes back mid-air (a bat, a jump pad, or a coyote jump after
walking off a ledge), the maneuver's timeline restarts like a fresh ground jump. So `unreachable`
also covers chains of bats and coyote jumps. Finding a chain that works is better done
with scripted `hold` lines, as `broken_bridge_crossing.route` does. With `verbose=1` the search
prints every try with where it ended and its highest point. When a search fails, the player is
put back where it started.

If the level starts a cutscene on entry, the route starts once the dialogue shows: begin it with
`dialogue`.

## Level renderer (`tools/render_level/`)

Renders a level, or part of it, to a PNG. Needs a window (not `--headless`).

```sh
Godot --path . res://tools/render_level/render_level.tscn -- level=res://...tscn out=/tmp/level.png [rect=x,y,w,h] [scale=2] [overlay=0]
```

The overlay shows rooms (yellow), checkpoints (green), portals (magenta), non-climbable solid tiles
(red) and a grid every 8 tiles labelled with tile coordinates. For the world map, `paths=all` draws
every road and place open, as at the end of the game (otherwise only what is open at the start).

## Tile tool (`tools/tiles/`)

Prints or edits a level's `TileMapLayer` and writes only that layer's `tile_map_data` line back, so
the diff stays one line.

```sh
Godot --headless --path . res://tools/tiles/tile_tool.tscn -- scene=res://...tscn [layer=Ground] ops="dump:-42,-14,1,21"
Godot --headless --path . res://tools/tiles/tile_tool.tscn -- scene=res://...tscn ops="stone:-23,7,-18,8;save"
```

Ops (tile coordinates, inclusive): `dump`, `stone` (non-climbable carved stone blocks), `terrain:T`
(0 Ground, 1 Grass, 2 Bridge, autotiled), `erase`, `save`. Neighbouring terrain is re-autotiled
after `stone` and `erase`.

`map:x0,y0:res://file.txt` paints an ASCII map with its top-left tile at `x0,y0`: `#` ground,
`b` bridge, `S` stone, `M` masonry (dark bricks, solid, not climbable), `^ v < >` spikes (pointing
up, down, left, right) on the level's `Spikes` layer, and decorations on its `Decor` layer: `,` grass,
`*` flower, `o` rock, `m` mushroom, `t` stump, `~` hanging vine, and trees `T` `Y` (tall), `D`
(dead), `P` (pine, 2 wide), drawn 3 cells up from the letter. `B` brick wall goes on the `Backdrop` layer,
`G` plank gate on `Decor` with wall behind it. `.` leaves the cell alone. `save_all` saves the layer and the `Spikes`,
`Decor` and `Backdrop` layers. Saving needs
an existing `tile_map_data = PackedByteArray(...)` line in the scene; for a new layer write
`PackedByteArray("AAA=")` first. Example: `world/world_01/left/broken_bridge/broken_bridge_map.txt`.

## Challenge rooms builder (`tools/challenge_rooms/`)

Builds `world/challenges/challenge_rooms.tscn` from the ASCII room maps in `world/challenges/rooms/`:
places the rooms one after another, adds rooms, checkpoints and entities, then paints the tiles with
the tile tool. See `world/challenges/README.md`.

```sh
GODOT=/path/to/Godot python3 tools/challenge_rooms/build.py --paint
python3 tools/challenge_rooms/build.py --dry     # check the maps and print where each room is
```

## World map builder (`tools/world_map/`)

Builds the world map (`world/overworld_01/world_map.tscn`) from `world/overworld_01/world_map.txt`:
checks that the story's route through the map works (what can be walked to after each chapter), then
writes tiles, collision, gates that open with the story, portals and their markers. See
`world/overworld_01/README.md`.

```sh
GODOT=/path/to/Godot python3 tools/world_map/build.py --paint
python3 tools/world_map/build.py --dry     # only check the route
```
