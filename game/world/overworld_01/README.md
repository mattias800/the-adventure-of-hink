# The world map

A compact **path map**, like Super Mario World's or Shovel Knight's: Hink moves along roads from stop
to stop, and every place is a stop. `world_map.txt` is the map: an ASCII grid in 16 px tiles, with the
gates, places, smoke and the story's stages in its `;` header. `tools/world_map/build.py` turns it
into `world_map.tscn`; `overworld_01.tscn` holds that scene plus the camera, clouds and sound, and
`Overworld01.cs` the cutscenes, smoke and road reveals. Edit the map file and rebuild; don't edit
`world_map.tscn`.

```sh
GODOT=/path/to/Godot python3 tools/world_map/build.py --paint   # check the stages, write, paint
python3 tools/world_map/build.py --dry                         # only check the stages
```

## Playing it

- At a stop, press a direction: if a road leaves that way, Hink walks it to the next stop. Press the
  opposite direction to turn back. Holding a direction carries him through junctions, but he always
  stops at a place.
- Standing on a place shows its name; interact (or jump) goes in.
- A road that has opened since Hink was last on the map is drawn in front of him when he comes back:
  the camera glides to it and follows it as it is drawn. That is how the map says where to go next.

## How the map leads the player

The owner's rule: the world guides the player, it doesn't tell them where to go. The owner chose a
path map over walking freely (2026-12-06): a free map with a linear story is mostly travel and
"where now?".

1. **Only open roads are there.** A road shows from the story stage that opens it, and is drawn in
   when it does. The place at its end appears with it.
2. **What blocks a road belongs to the world**: no bridge over the river until the broken bridge is
   crossed (then a rope bridge), trees the attackers felled (cleared by the interlude), the trail over
   the ridge (found in the mountain pass), the lizardfolk's palisades (open after the dig site), the
   sealed door's road (when all three keystones are lit). Closed, they show what stands there.
3. **Landmarks you can see**: the fort across the river from the start, the burnt village smoking
   until Hink comes home, smoke over the dig site after the fort's lookout, the sealed door with its
   three lamps in the valley.
4. **Places look like places** (Chrono Trigger's spirit): the village's houses (burnt after the
   attack), the windmill, the fort's gatehouse, a tent at the pass, huts at the dig site, ruins in
   the lake, the broken bridge's two ends.
5. **Compact.** 30x21 tiles for a 20x11-tile screen, so the next place is never far.

## The route

| Done | Roads that open | Where to |
|---|---|---|
| (start) | the windmill, village, forests, fields, the broken bridge's north end | the broken bridge |
| broken bridge | the rope bridge; the south bank road to the fort | the old fort |
| old fort | the soldiers' pontoon from the fort straight to the village | the village (the interlude) |
| interlude | north through the felled trees to the pass on the ridge | the mountain pass |
| mountain pass | over the ridge to the dig site | the dig site |
| dig site | through the palisades: west to the dying north and the ruins in the lake, east to the storm peak | the three keystones |
| all three keystones | the road to the sealed door | inside the mountain |

The `stage` lines in the map's header walk the roads for each row of this table and fail the build if
a place can be reached too early or not at all, or if a road or place is never reached. Routes
`world_map_closed`, `world_map_open`, `world_map_reveal` and `world_map_village` check it in the game.

## Secrets

A secret road is a gate like any other, with a requirement the story never sets on its own, for
example `; gate s secret_western_forest closed=T`: a level's secret exit marks it done
(`ChaptersState.Complete("secret_western_forest")`), and the road draws in when Hink comes back to the
map, to a hidden place at its end. Add a `stage` line with the secret id so the check covers it.
There is room for them: the south bank east of the fort, behind the forests, the valley's corners.

## Map file format

- Roads: `=` road, `b` bridge, gate letters, and places. Roads are one cell wide and touch only where
  they meet. A stop is a place, or a road cell where three or more roads meet; a road must end at a
  stop. Scenery: `.` grass, `,` dead ground, `:` field, `%` ruins, `~` water, `T` forest, `P` dead
  pines, `^` mountains, `H` village houses, `#` fort walls, `x` nothing, the 4x2 landmarks `V` (the
  mountain's crater) and `S` (the storm peak).
- `; gate G requires under=U look=L closed=C`: road cells marked `G` open when the chapters in
  `requires` are done. `look` is how the open road is drawn (`=` road, `b` bridge), `under` what lies
  beneath (`~` water), `closed` what stands there until then.
- `; portal G Name stage=N target=Portal icon=x,y [bridge] [water] [door] [shown]`: the place at the
  cell marked `G`. `icon` is a tile of `Tileset_Arranged.png`'s atlas (`icon=village`: one of the
  village's houses); `bridge` draws a broken bridge's end; `water` puts it out in the water; `door`
  draws the sealed door (`SealDoor`, its lamps are the keystones of the gate next to it). A place shows
  once it can be walked to, or from the start with `shown`.
- `; smoke Name x,y`: a smoke column over that cell (hidden; `Overworld01.cs` shows it).
- `; stage ids: places`: with those chapters done (`-` for none), walking the open roads from the
  windmill reaches these places, and not those marked `!`. Stages are in story order; a road or place
  needs only the chapters its first stage adds.

The builder writes each road as a `MapPath` under `Paths` (a `PathMap`), with its own `Road`, `Bridge`
and `Closed` layers, so it can stay hidden and be drawn in. Painting: `H` cells are the village's
houses, on two layers, `Village` and `VillageBurnt` (`Overworld01.cs` shows the burnt one from the
attack until the ending). Water and forests are painted 3 cells past the map's edges so they run on;
mountains are 2x2 peaks where an aligned 2x2 block is all mountain, small rocks elsewhere. Water needs
at least two rows between shores; a lone road or bridge cell is drawn as the middle of a short line.
Render the whole map open with `tools/render_level` and `paths=all`.
