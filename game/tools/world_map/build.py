#!/usr/bin/env python3
"""Build the world map (world/overworld_01/world_map.tscn) from its ASCII map.

    python3 tools/world_map/build.py                      # check the route, write the scene
    GODOT=/path/to/Godot python3 tools/world_map/build.py --paint   # ...and paint the tiles
    python3 tools/world_map/build.py --dry                # only check the route

The map is a path map: Hink moves along roads from stop to stop. The map file
(world/overworld_01/world_map.txt) holds the grid and, in its ';' header, the gates on the roads that
open with the story, the places (portals), smoke and the story's stages. See
world/overworld_01/README.md. The scene is generated: edit the map file and rebuild, not the scene.
"""
import os
import random
import re
import subprocess
import sys
from collections import deque

GAME = os.path.normpath(os.path.join(os.path.dirname(__file__), '..', '..'))
MAP = os.path.join(GAME, 'world', 'overworld_01', 'world_map.txt')
SCENE = os.path.join(GAME, 'world', 'overworld_01', 'world_map.tscn')
TILE = 16

# Scenery only: Hink walks on the paths, never on the ground.
SCENERY = set('.,:%~TP^H#xVS')
ROAD = set('=b')
STEPS = [(0, -1), (0, 1), (-1, 0), (1, 0)]
# Where the smoke scene's emitters are centred (world/overworld_01/village_smoke/village_smoke.tscn).
SMOKE_CENTER = (126, 96)
# A portal's label bubble shows at its origin, this far above its cell's centre.
LABEL_ABOVE = 18
ASH = '0.62, 0.6, 0.66, 1'
DEAD_TREES = '0.55, 0.5, 0.55, 1'
ATLAS = 'world/overworld_01/Art/RPG Overworld Tileset 28-08-23/Tileset_Arranged.png'


def fail(msg):
    sys.exit(f'world_map: {msg}')


def read_map():
    gates, portals, smokes, stages, grid = {}, {}, [], [], []
    for raw in open(MAP, encoding='utf-8').read().splitlines():
        if not raw.startswith(';'):
            if raw.strip():
                grid.append(raw)
            continue
        words = raw[1:].split()
        if not words:
            continue
        kind = words[0]
        opts = {w.split('=', 1)[0]: w.split('=', 1)[1] for w in words[2:] if '=' in w}
        flags = {w for w in words[3:] if '=' not in w}
        if kind == 'gate':
            gates[words[1]] = {'requires': words[2], 'under': opts.get('under', '.'),
                               'look': opts.get('look', '='), 'closed': opts.get('closed', '')}
        elif kind == 'portal':
            portals[words[1]] = {'name': words[2], 'stage': int(opts['stage']), 'target': opts.get('target', ''),
                                 'icon': opts.get('icon', ''), 'bridge': 'bridge' in flags,
                                 'water': 'water' in flags, 'door': 'door' in flags,
                                 'shown': 'shown' in flags or 'door' in flags}
        elif kind == 'smoke':
            x, y = (int(v) for v in words[2].split(','))
            smokes.append((words[1], x, y))
        elif kind == 'stage':
            m = re.match(r'stage (.*?):(.*)', raw[1:].strip())
            if m:
                done = frozenset(m.group(1).split()) - {'-'}
                stages.append((done, m.group(2).split()))
    width = len(grid[0])
    for i, row in enumerate(grid):
        if len(row) != width:
            fail(f'row {i} is {len(row)} wide, not {width}')
        for x, c in enumerate(row):
            if c not in SCENERY | ROAD | set(gates) | set(portals):
                fail(f'unknown glyph {c!r} at {x},{i}')
    for g in portals:
        if len(cells_of(grid, g)) != 1:
            fail(f'portal {g} must be on the map exactly once')
    return gates, portals, smokes, stages, grid


def cells_of(grid, glyphs):
    return [(x, y) for y, row in enumerate(grid) for x, c in enumerate(row) if c in glyphs]


def requirements(text):
    return frozenset(r for r in text.split(',') if r)


def build_graph(gates, portals, grid):
    """Stops (places, and road cells where three or more ways meet) and the paths between them."""
    h, w = len(grid), len(grid[0])
    on_path = set(cells_of(grid, ROAD | set(gates) | set(portals)))

    def ways(c):
        return [(c[0] + dx, c[1] + dy) for dx, dy in STEPS if (c[0] + dx, c[1] + dy) in on_path]

    place = {cells_of(grid, g)[0]: g for g in portals}
    stops = set(place) | {c for c in on_path if len(ways(c)) >= 3}
    paths, seen = [], set()
    for stop in sorted(stops, key=lambda c: (c[1], c[0])):
        for first in ways(stop):
            cells, prev, cur = [stop], stop, first
            while cur not in stops:
                cells.append(cur)
                nxt = [n for n in ways(cur) if n != prev]
                if len(nxt) != 1:
                    fail(f'the road ends at {cur[0]},{cur[1]} without a place')
                prev, cur = cur, nxt[0]
            cells.append(cur)
            key = frozenset([tuple(cells), tuple(reversed(cells))])
            if key in seen:
                continue
            seen.add(key)
            needs = frozenset()
            for x, y in cells:
                if grid[y][x] in gates:
                    needs |= requirements(gates[grid[y][x]]['requires'])
            paths.append({'cells': cells, 'gates': needs})
    for g, p in portals.items():
        c = cells_of(grid, g)[0]
        if not ways(c):
            fail(f'{p["name"]} has no road to it')
    return place, stops, paths


def check_stages(portals, place, paths, stages, grid):
    """Walk the paths from the windmill at each stage of the story. A path and a place show from the
    first stage where they can be walked to; the stage lines' portal lists are checked."""
    windmill = next(c for c, g in place.items() if portals[g]['name'] == 'WindmillPortal')
    first_path, first_place, ok = {}, {}, True
    # A path or place needs only the chapters that opened it: what its stage adds to the one before.
    before = frozenset()
    for done, expects in stages:
        new, before = done - before, done
        reached, todo = {windmill}, deque([windmill])
        while todo:
            at = todo.popleft()
            for i, p in enumerate(paths):
                ends = (p['cells'][0], p['cells'][-1])
                if at in ends and p['gates'] <= done:
                    first_path.setdefault(i, new)
                    other = ends[1] if at == ends[0] else ends[0]
                    if other not in reached:
                        reached.add(other)
                        todo.append(other)
        for c in reached:
            if c in place:
                first_place.setdefault(place[c], new)
        label = ' '.join(sorted(done)) or '(start)'
        for e in expects:
            want = not e.startswith('!')
            g = e.lstrip('!')
            if (cells_of(grid, g)[0] in reached) != want:
                print(f'  FAIL {label}: {portals[g]["name"]} is {"not " if want else ""}reachable')
                ok = False
    for i, p in enumerate(paths):
        if i not in first_path:
            a, b = p['cells'][0], p['cells'][-1]
            print(f'  FAIL the path {a} to {b} is never reached')
            ok = False
    for g, p in portals.items():
        if g not in first_place:
            print(f'  FAIL {p["name"]} is never reached')
            ok = False
    if not ok:
        fail('stage checks failed')
    print(f'route: {len(stages)} stages, {len(paths)} paths pass')
    return first_path, first_place


def existing_uid():
    if os.path.exists(SCENE):
        m = re.search(r'uid="(uid://[a-z0-9]+)"', open(SCENE, encoding='utf-8').readline())
        if m:
            return m.group(1)
    return 'uid://' + ''.join(random.choice('abcdefghijklmnopqrstuvwxyz0123456789') for _ in range(13))


def script_uid(path):
    uid_file = os.path.join(GAME, path + '.uid')
    if os.path.exists(uid_file):
        return open(uid_file, encoding='utf-8').read().strip()
    return None


def centre(c):
    return c[0] * TILE + TILE // 2, c[1] * TILE + TILE // 2


def write_scene(gates, portals, smokes, grid, place, paths, first_path, first_place):
    ext, subs, nodes = [], [], []
    ids = {}

    def res(kind, path, uid=None):
        if path not in ids:
            ids[path] = f'{len(ids) + 1}_res'
            u = f' uid="{uid}"' if uid else ''
            ext.append(f'[ext_resource type="{kind}"{u} path="res://{path}" id="{ids[path]}"]')
        return ids[path]

    tiles = res('TileSet', 'world/overworld_01/overworld_01_alt_2.tres', 'uid://b3cd5qps8h40u')
    lakes = res('TileSet', 'world/overworld_01/overworld_01_alt_lakes.tres', 'uid://bkb8cyw3abtik')
    atlas = res('Texture2D', ATLAS, 'uid://c86t0ru85olab')
    path_script = res('Script', 'src/features/world_map/MapPath.cs', script_uid('src/features/world_map/MapPath.cs'))
    map_script = res('Script', 'src/features/world_map/PathMap.cs', script_uid('src/features/world_map/PathMap.cs'))
    door_script = res('Script', 'src/features/world_map/SealDoor.cs', script_uid('src/features/world_map/SealDoor.cs'))
    portal_scene = res('PackedScene', 'src/features/portals/blocking_portal.tscn', 'uid://bj0cp8s01gead')
    smoke_scene = res('PackedScene', 'world/overworld_01/village_smoke/village_smoke.tscn')
    subs.append('[sub_resource type="RectangleShape2D" id="PortalShape"]\nsize = Vector2(12, 12)\n')

    def layer(name, parent, tileset, modulate=None):
        tint = f'modulate = Color({modulate})\n' if modulate else ''
        nodes.append(f'[node name="{name}" type="TileMapLayer" parent="{parent}"]\n{tint}'
                     f'tile_map_data = PackedByteArray("AAA=")\ntile_set = ExtResource("{tileset}")\n'
                     f'collision_enabled = false\n')

    def needs(done):
        return ','.join(sorted(done))

    nodes.append('[node name="WorldMap" type="Node2D"]\n')
    # The village has two looks, as it was and burnt: Overworld01.cs shows one.
    for name, tileset, tint in [('Ground', tiles, None), ('Soil', tiles, None), ('Ash', tiles, ASH),
                                ('Water', lakes, None), ('Bridges', tiles, None), ('Trees', tiles, None),
                                ('DeadTrees', tiles, DEAD_TREES), ('Buildings', tiles, None),
                                ('Village', tiles, None), ('VillageBurnt', tiles, None),
                                ('Mountains', tiles, None)]:
        layer(name, '.', tileset, tint)

    # The paths, each with its own layers so it can stay hidden until it opens and then be drawn in.
    nodes.append(f'[node name="Paths" type="Node2D" parent="."]\nscript = ExtResource("{map_script}")\n')
    for i, p in enumerate(paths):
        a, b = p['cells'][0], p['cells'][-1]
        name = f'Path_{a[0]}_{a[1]}_{b[0]}_{b[1]}'
        points = ', '.join(f'{x}, {y}' for c in p['cells'] for x, y in [centre(c)])
        nodes.append(f'[node name="{name}" type="Node2D" parent="Paths"]\nscript = ExtResource("{path_script}")\n'
                     f'Requires = "{needs(first_path[i])}"\nPoints = PackedVector2Array({points})\n')
        glyphs = {grid[y][x] for x, y in p['cells']}
        layer('Road', f'Paths/{name}', tiles)
        if 'b' in glyphs or any(gates[g]['look'] == 'b' for g in glyphs if g in gates):
            layer('Bridge', f'Paths/{name}', tiles)
        if any(gates[g]['closed'] for g in glyphs if g in gates):
            layer('Closed', f'Paths/{name}', tiles)

    nodes.append('[node name="Portals" type="Node2D" parent="."]\n')
    for g, p in portals.items():
        c = cells_of(grid, g)[0]
        cx, cy = centre(c)
        props = f'position = Vector2({cx}, {cy - LABEL_ABOVE})\ncollision_layer = 8192\nNextStage = {p["stage"]}\n'
        if p['target']:
            props += f'TargetPortalName = "{p["target"]}"\n'
        if not p['shown'] and first_place[g]:
            props += f'Requires = "{needs(first_place[g])}"\n'
        nodes.append(f'[node name="{p["name"]}" parent="Portals" instance=ExtResource("{portal_scene}")]\n{props}')
        nodes.append(f'[node name="CollisionShape2D" type="CollisionShape2D" parent="Portals/{p["name"]}"]\n'
                     f'position = Vector2(0, {LABEL_ABOVE})\nshape = SubResource("PortalShape")\n')
        nodes.append(f'[node name="SpawnPoint" parent="Portals/{p["name"]}" index="1"]\n'
                     f'position = Vector2(0, {LABEL_ABOVE})\n')
        if re.fullmatch(r'\d+,\d+', p['icon']):
            ix, iy = (int(v) for v in p['icon'].split(','))
            key = f'Icon_{ix}_{iy}'
            if not any(s.startswith(f'[sub_resource type="AtlasTexture" id="{key}"]') for s in subs):
                subs.append(f'[sub_resource type="AtlasTexture" id="{key}"]\natlas = ExtResource("{atlas}")\n'
                            f'region = Rect2({ix * TILE}, {iy * TILE}, {TILE}, {TILE})\n')
            nodes.append(f'[node name="Icon" type="Sprite2D" parent="Portals/{p["name"]}"]\n'
                         f'position = Vector2(0, {LABEL_ABOVE})\ntexture = SubResource("{key}")\n')
        if p['door']:
            keystones = next(gates[grid[y][x]]['requires'] for x, y in gate_neighbours(c, grid, gates))
            nodes.append(f'[node name="SealDoor" type="Node2D" parent="."]\nposition = Vector2({cx}, {cy})\n'
                         f'script = ExtResource("{door_script}")\nKeystones = "{keystones}"\n')

    for name, x, y in smokes:
        nodes.append(f'[node name="{name}" parent="." instance=ExtResource("{smoke_scene}")]\n'
                     f'visible = false\nposition = Vector2({x * TILE + TILE // 2 - SMOKE_CENTER[0]}, '
                     f'{y * TILE + TILE // 2 - SMOKE_CENTER[1]})\n')
    vx, vy = next(c for c, g in place.items() if portals[g]['name'] == 'HometownPortal')
    nodes.append(f'[node name="VillageView" type="Marker2D" parent="."]\n'
                 f'position = Vector2({vx * TILE + TILE // 2}, {vy * TILE})\n')

    header = f'[gd_scene format=3 uid="{existing_uid()}"]\n'
    with open(SCENE, 'w', encoding='utf-8', newline='\n') as f:
        f.write(header + '\n' + '\n'.join(ext) + '\n\n' + '\n'.join(subs) + '\n' + '\n'.join(nodes))
    print(f'wrote {os.path.relpath(SCENE, GAME)}: {len(grid[0])}x{len(grid)} tiles '
          f'({len(grid[0]) * TILE}x{len(grid) * TILE} px)')


def gate_neighbours(c, grid, gates):
    """The gate cells next to a cell (the sealed door's road)."""
    out = [(c[0] + dx, c[1] + dy) for dx, dy in STEPS]
    out = [n for n in out if 0 <= n[1] < len(grid) and 0 <= n[0] < len(grid[0]) and grid[n[1]][n[0]] in gates]
    if not out:
        fail('the door needs a gate on the road next to it (its keystones)')
    return out


def main():
    gates, portals, smokes, stages, grid = read_map()
    place, stops, paths = build_graph(gates, portals, grid)
    first_path, first_place = check_stages(portals, place, paths, stages, grid)
    if '--dry' in sys.argv:
        return
    write_scene(gates, portals, smokes, grid, place, paths, first_path, first_place)
    if '--paint' in sys.argv:
        godot = os.environ.get('GODOT', 'godot')
        subprocess.run([godot, '--headless', '--path', GAME, 'res://tools/world_map/paint.tscn', '--',
                        'map=res://world/overworld_01/world_map.txt', 'scene=res://world/overworld_01/world_map.tscn'],
                       check=True)


if __name__ == '__main__':
    main()
