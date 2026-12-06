# The world map

`world_map.txt` is the map: an ASCII grid in 16 px tiles, with the gates, portals, smoke and route
checks in its `;` header. `tools/world_map/build.py` turns it into `world_map.tscn` (tiles, collision,
gates, portals); `overworld_01.tscn` holds that scene plus the camera, clouds and sound, and
`Overworld01.cs` the cutscenes and smoke. Edit the map file and rebuild; don't edit `world_map.tscn`.

```sh
GODOT=/path/to/Godot python3 tools/world_map/build.py --paint   # check the route, write, paint
python3 tools/world_map/build.py --dry                         # only check the route
```

## How the map leads the player

The owner's rule: the world guides the player, it doesn't tell them where to go. So:

1. **Closed until the story opens it.** Gates block the way in ways that belong to the world, and
   open with the story (`MapGate`): the river has no bridge until the broken bridge is crossed (then a
   rope bridge), the attackers felled trees across the road east (cleared by the interlude), the trail
   over the ridge is found in the mountain pass, and the lizardfolk's palisades open after the dig
   site. At any point only a few places can be reached, so a wrong turn costs little.
2. **Roads are breadcrumbs.** Every story place is at the end of a road, and a road that runs into a
   gate continues behind it.
3. **Exits face forward.** A chapter's exit puts Hink where the road onward starts: the fort's gate
   faces the village across the river, and the mountain pass comes out at the dig site. Walking back
   out of a chapter's first room returns to its place on the map.
4. **Something you can see pulls you.** The map is small for its screen (44x28 tiles, a screen is
   20x11), so the places that matter next are in view: the burnt village smokes until Hink comes home
   (the interlude), and from the fort's gate it is right across the river; the felled trees can be seen
   from the village; smoke over the dig site after Hink sees it from the fort's lookout; the sealed
   door with its three keystone lamps in the valley, visible long before it opens.
5. **Places look like places**, as in Chrono Trigger: the village's houses (burnt after the attack),
   the windmill, the fort's gatehouse, a soldiers' tent at the foot of the pass, huts at the dig site,
   ruins on the lake's island, the broken bridge's two ends. Their name shows when Hink comes near. The
   map is walked freely, so there are no level dots: a place is simply not there until it can be walked
   to (the mountain's door is the exception, shown sealed).

## The route

| Done | What opens | Where to |
|---|---|---|
| (start) | the village area; the broken bridge's north end | the road from the windmill to the bridge |
| broken bridge | the rope bridge; the south bank | the road to the old fort |
| old fort | (the fort's gate faces the smoking village across the river) | the village, where the interlude plays |
| interlude | the felled trees are gone | the road east to the mountain pass |
| mountain pass | the trail over the ridge into the valley | the dig site (the pass comes out there) |
| dig site | the palisades west and east | sunken ruins (causeway), dying north, storm peak |
| all three keystones | the door under the mountain's crater | inside the mountain |

The `check` lines in the map's header walk the map for each row of this table and fail the build if
a place can be reached too early or not at all. The routes `world_map_closed` and `world_map_open`
check the gates in the game.

## Map file format

Glyphs are listed at the top of `world_map.txt`. Walkable: `.` grass, `,` dead ground, `:` field,
`%` ruins, `=` road, `b` bridge. Blocked: `~` water, `T` forest, `P` dead pines, `^` mountains, `H`
village, `#` fort walls, `x` nothing drawn, and the 4x2 landmarks `V` (the mountain's crater) and `S`
(the storm peak).

- `; gate G requires under=U closed=C open=O`: cells marked `G` are blocked and drawn as `C` until
  the chapters in `requires` are done, then walkable and drawn as `O`; `U` is drawn under both.
  Each connected group of `G` cells becomes one `MapGate` node.
- `; portal G Name stage=N target=Portal spawn=dir requires=ids icon=x,y [bridge] [door]`: the cell
  marked `G` is the portal (blocked). Hink arrives on the `spawn` side. It is drawn as `icon`, a tile of
  `Tileset_Arranged.png`'s atlas (`icon=village`: one of the village's houses); `bridge` draws a bridge
  end over the water; `door` draws the sealed door (`SealDoor`). Without any, a road leads into the
  cell (the forests).
- `; smoke Name x,y`: a smoke column over that cell (hidden; `Overworld01.cs` shows it).
- `; check ids: portals`: with those chapters done (`-` for none), walking from the windmill reaches
  these portals, and not those marked `!`. Every portal that can be reached must also be shown.

Painting: `H` cells are the village's houses, on two layers, `Village` and `VillageBurnt`
(`Overworld01.cs` shows the burnt one from the attack until the ending). The dying north is sand and
pines greyed out (the `Ash` and `DeadTrees` layers); water and forests are painted 3 cells past the
map's edges so they run on; mountains are 2x2 peaks where an aligned 2x2 block is all mountain, small
rocks elsewhere. Water needs at least two rows between shores, and a bridge at least two cells, or
the autotiling breaks.
