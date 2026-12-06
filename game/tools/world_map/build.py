#!/usr/bin/env python3
"""Build the world map (world/overworld_01/world_map.tscn) from its ASCII map.

    python3 tools/world_map/build.py                      # check the route, write the scene
    GODOT=/path/to/Godot python3 tools/world_map/build.py --paint   # ...and paint the tiles
    python3 tools/world_map/build.py --dry                # only check the route

The map file (world/overworld_01/world_map.txt) holds the grid and, in its ';' header, the gates
that open with the story, the portals and the route checks. See world/overworld_01/README.md.
The scene is generated: edit the map file and rebuild, not the scene.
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

WALKABLE = set('.,:%=b')
BLOCKED = set('~TP^H#VSx')
DIRS = {'up': (0, -1), 'down': (0, 1), 'left': (-1, 0), 'right': (1, 0)}
# Where the smoke scene's emitters are centred (world/overworld_01/village_smoke/village_smoke.tscn).
SMOKE_CENTER = (126, 96)
# A portal's label bubble shows at its origin, this far above the cell it blocks.
LABEL_ABOVE = 18
ASH = '0.62, 0.6, 0.66, 1'
DEAD_TREES = '0.55, 0.5, 0.55, 1'


def fail(msg):
    sys.exit(f'world_map: {msg}')


def read_map():
    gates, portals, smokes, checks, grid = {}, {}, [], [], []
    for raw in open(MAP, encoding='utf-8').read().splitlines():
        if not raw.startswith(';'):
            if raw.strip():
                grid.append(raw)
            continue
        words = raw[1:].split()
        if not words:
            continue
        kind = words[0]
        opts = dict(w.split('=', 1) for w in words[2:] if '=' in w) if len(words) > 2 else {}
        if kind == 'gate':
            g = words[1]
            gates[g] = {'requires': words[2], 'under': opts.get('under', '.'),
                        'closed': opts.get('closed'), 'open': opts.get('open')}
        elif kind == 'portal':
            p = words[1]
            portals[p] = {'name': words[2], 'stage': int(opts['stage']), 'target': opts.get('target', ''),
                          'spawn': opts.get('spawn', 'down'), 'requires': opts.get('requires', ''),
                          'chapter': opts.get('chapter', ''),
                          'after': opts.get('after', opts.get('requires', '')),
                          'door': 'door' in words[3:]}
            if portals[p]['spawn'] not in DIRS:
                fail(f'portal {p}: spawn must be one of {", ".join(DIRS)}')
        elif kind == 'smoke':
            x, y = (int(v) for v in words[2].split(','))
            smokes.append((words[1], x, y))
        elif kind == 'check':
            m = re.match(r'check (.*?):(.*)', raw[1:].strip())
            if m:
                done = set(m.group(1).split()) - {'-'}
                checks.append((done, m.group(2).split()))
    width = len(grid[0])
    for i, row in enumerate(grid):
        if len(row) != width:
            fail(f'row {i} is {len(row)} wide, not {width}')
        for x, c in enumerate(row):
            if c not in WALKABLE | BLOCKED | set(gates) | set(portals):
                fail(f'unknown glyph {c!r} at {x},{i}')
    return gates, portals, smokes, checks, grid


def cells_of(grid, glyphs):
    return [(x, y) for y, row in enumerate(grid) for x, c in enumerate(row) if c in glyphs]


def find(grid, glyph):
    found = cells_of(grid, glyph)
    if len(found) != 1:
        fail(f'portal {glyph} must be on the map exactly once')
    return found[0]


def spawn_cell(grid, portals, glyph):
    x, y = find(grid, glyph)
    dx, dy = DIRS[portals[glyph]['spawn']]
    return x + dx, y + dy


def requirements(text):
    return {r for r in text.split(',') if r}


def check_route(gates, portals, checks, grid):
    """Walk the map from the windmill for each check's set of done chapters."""
    h, w = len(grid), len(grid[0])
    start = spawn_cell(grid, portals, next(g for g, p in portals.items() if p['name'] == 'WindmillPortal'))
    for g in portals:
        sx, sy = spawn_cell(grid, portals, g)
        if grid[sy][sx] not in WALKABLE:
            fail(f'portal {g} spawns Hink on {grid[sy][sx]!r} at {sx},{sy}')
    ok = True
    for done, expects in checks:
        def passable(x, y):
            c = grid[y][x]
            return c in WALKABLE or (c in gates and requirements(gates[c]['requires']) <= done)

        seen, todo = {start}, deque([start])
        while todo:
            x, y = todo.popleft()
            for dx, dy in DIRS.values():
                n = (x + dx, y + dy)
                if 0 <= n[0] < w and 0 <= n[1] < h and n not in seen and passable(*n):
                    seen.add(n)
                    todo.append(n)

        def reachable(g):
            x, y = find(grid, g)
            return any((x + dx, y + dy) in seen for dx, dy in DIRS.values())

        label = ' '.join(sorted(done)) or '(start)'
        for e in expects:
            want = not e.startswith('!')
            g = e.lstrip('!')
            if reachable(g) != want:
                print(f'  FAIL {label}: {portals[g]["name"]} is {"not " if want else ""}reachable')
                ok = False
        for g, p in portals.items():
            if reachable(g) and not p['door'] and not requirements(p['requires']) <= done:
                print(f'  FAIL {label}: {p["name"]} can be walked to before it shows ({p["requires"]})')
                ok = False
    if not ok:
        fail('route checks failed')
    print(f'route: {len(checks)} checks pass')


def components(cells):
    """Groups of 4-connected cells."""
    left, groups = set(cells), []
    while left:
        first = left.pop()
        group, todo = [first], [first]
        while todo:
            x, y = todo.pop()
            for dx, dy in DIRS.values():
                n = (x + dx, y + dy)
                if n in left:
                    left.remove(n)
                    group.append(n)
                    todo.append(n)
        groups.append(sorted(group, key=lambda c: (c[1], c[0])))
    return sorted(groups, key=lambda g: (g[0][1], g[0][0]))


def rects(cells):
    """Cover cells with few rectangles: runs along rows, merged down where they line up."""
    cells = set(cells)
    runs = {}
    for y in sorted({c[1] for c in cells}):
        xs = sorted(x for x, cy in cells if cy == y)
        start = prev = None
        for x in xs + [None]:
            if x is not None and prev is not None and x == prev + 1:
                prev = x
                continue
            if start is not None:
                runs.setdefault(y, []).append((start, prev))
            start = prev = x
    out = []
    open_ = {}
    for y in sorted(runs):
        nxt = {}
        for run in runs[y]:
            if run in open_ and open_[run][3] == y - 1:
                x0, y0, x1, _ = open_.pop(run)
                nxt[run] = (x0, y0, x1, y)
            else:
                nxt[run] = (run[0], y, run[1], y)
        out.extend(open_.values())
        open_ = nxt
    out.extend(open_.values())
    return out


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


def write_scene(gates, portals, smokes, grid):
    ext, subs, nodes = [], [], []
    ids = {}

    def res(kind, path, uid=None):
        key = path
        if key not in ids:
            ids[key] = f'{len(ids) + 1}_res'
            u = f' uid="{uid}"' if uid else ''
            ext.append(f'[ext_resource type="{kind}"{u} path="res://{path}" id="{ids[key]}"]')
        return ids[key]

    shapes = {}

    def shape(w, h):
        key = (w, h)
        if key not in shapes:
            shapes[key] = f'RectangleShape2D_{w}x{h}'
            subs.append(f'[sub_resource type="RectangleShape2D" id="{shapes[key]}"]\nsize = Vector2({w}, {h})\n')
        return shapes[key]

    tiles = res('TileSet', 'world/overworld_01/overworld_01_alt_2.tres', 'uid://b3cd5qps8h40u')
    lakes = res('TileSet', 'world/overworld_01/overworld_01_alt_lakes.tres', 'uid://bkb8cyw3abtik')
    gate_script = res('Script', 'src/features/world_map/MapGate.cs', script_uid('src/features/world_map/MapGate.cs'))
    marker_script = res('Script', 'src/features/world_map/MapMarker.cs',
                        script_uid('src/features/world_map/MapMarker.cs'))
    door_script = res('Script', 'src/features/world_map/SealDoor.cs', script_uid('src/features/world_map/SealDoor.cs'))
    portal_scene = res('PackedScene', 'src/features/portals/blocking_portal.tscn', 'uid://bj0cp8s01gead')
    smoke_scene = res('PackedScene', 'world/overworld_01/village_smoke/village_smoke.tscn')

    def layer(name, parent, tileset, modulate=None):
        tint = f'modulate = Color({modulate})\n' if modulate else ''
        nodes.append(f'[node name="{name}" type="TileMapLayer" parent="{parent}"]\n{tint}'
                     f'tile_map_data = PackedByteArray("AAA=")\ntile_set = ExtResource("{tileset}")\n'
                     f'collision_enabled = false\n')

    def body(name, parent, cells):
        nodes.append(f'[node name="{name}" type="StaticBody2D" parent="{parent}"]\ncollision_mask = 0\n')
        path = name if parent == '.' else f'{parent}/{name}'
        for i, (x0, y0, x1, y1) in enumerate(rects(cells)):
            w, h = (x1 - x0 + 1) * TILE, (y1 - y0 + 1) * TILE
            nodes.append(f'[node name="Shape{i}" type="CollisionShape2D" parent="{path}"]\n'
                         f'position = Vector2({x0 * TILE + w / 2:g}, {y0 * TILE + h / 2:g})\n'
                         f'shape = SubResource("{shape(w, h)}")\n')

    nodes.append('[node name="WorldMap" type="Node2D"]\n')
    # The dying north is drawn with sand and pines, greyed out.
    for name, tileset, tint in [('Ground', tiles, None), ('Soil', tiles, None), ('Ash', tiles, ASH),
                                ('Water', lakes, None), ('Roads', tiles, None), ('Bridges', tiles, None),
                                ('Trees', tiles, None), ('DeadTrees', tiles, DEAD_TREES),
                                ('Buildings', tiles, None), ('Mountains', tiles, None)]:
        layer(name, '.', tileset, tint)

    doors = [cells_of(grid, g)[0] for g, p in portals.items() if p['door']]
    body('Blockers', '.', cells_of(grid, BLOCKED) + doors)

    nodes.append('[node name="Gates" type="Node2D" parent="."]\n')
    for g, gate in gates.items():
        for i, group in enumerate(components(cells_of(grid, g))):
            name = f'Gate_{g}{i + 1}'
            nodes.append(f'[node name="{name}" type="Node2D" parent="Gates"]\nscript = ExtResource("{gate_script}")\n'
                         f'Requires = "{gate["requires"]}"\n')
            for part in ('Closed', 'Open'):
                look = gate[part.lower()]
                if look:
                    layer(part, f'Gates/{name}', lakes if look == '~' else tiles)
            body('Body', f'Gates/{name}', group)

    nodes.append('[node name="Portals" type="Node2D" parent="."]\n')
    portal_shape = shape(12, 12)
    for g, p in portals.items():
        x, y = find(grid, g)
        cx, cy = x * TILE + TILE // 2, y * TILE + TILE // 2
        dx, dy = DIRS[p['spawn']]
        props = f'position = Vector2({cx}, {cy - LABEL_ABOVE})\nNextStage = {p["stage"]}\n'
        if p['target']:
            props += f'TargetPortalName = "{p["target"]}"\n'
        if p['requires']:
            props += f'Requires = "{p["requires"]}"\n'
        nodes.append(f'[node name="{p["name"]}" parent="Portals" instance=ExtResource("{portal_scene}")]\n{props}')
        nodes.append(f'[node name="CollisionShape2D" type="CollisionShape2D" parent="Portals/{p["name"]}"]\n'
                     f'position = Vector2(0, {LABEL_ABOVE})\nshape = SubResource("{portal_shape}")\n')
        nodes.append(f'[node name="SpawnPoint" parent="Portals/{p["name"]}" index="1"]\n'
                     f'position = Vector2({dx * TILE}, {LABEL_ABOVE + dy * TILE})\n')
        if p['door']:
            nodes.append(f'[node name="SealDoor" type="Node2D" parent="."]\nposition = Vector2({cx}, {cy})\n'
                         f'script = ExtResource("{door_script}")\n'
                         f'Keystones = "{p["requires"]}"\n')
        else:
            nodes.append(f'[node name="Marker" type="Node2D" parent="Portals/{p["name"]}"]\n'
                         f'position = Vector2(0, {LABEL_ABOVE})\nscript = ExtResource("{marker_script}")\n'
                         f'Chapter = "{p["chapter"]}"\nAfter = "{p["after"]}"\n')

    for name, x, y in smokes:
        nodes.append(f'[node name="{name}" parent="." instance=ExtResource("{smoke_scene}")]\n'
                     f'visible = false\nposition = Vector2({x * TILE + TILE // 2 - SMOKE_CENTER[0]}, '
                     f'{y * TILE + TILE // 2 - SMOKE_CENTER[1]})\n')
    vx, vy = find(grid, next(g for g, p in portals.items() if p['name'] == 'HometownPortal'))
    nodes.append(f'[node name="VillageView" type="Marker2D" parent="."]\n'
                 f'position = Vector2({vx * TILE + TILE // 2}, {vy * TILE})\n')

    header = f'[gd_scene format=3 uid="{existing_uid()}"]\n'
    with open(SCENE, 'w', encoding='utf-8', newline='\n') as f:
        f.write(header + '\n' + '\n'.join(ext) + '\n\n' + '\n'.join(subs) + '\n' + '\n'.join(nodes))
    print(f'wrote {os.path.relpath(SCENE, GAME)}: {len(grid[0])}x{len(grid)} tiles '
          f'({len(grid[0]) * TILE}x{len(grid) * TILE} px)')


def main():
    gates, portals, smokes, checks, grid = read_map()
    check_route(gates, portals, checks, grid)
    if '--dry' in sys.argv:
        return
    write_scene(gates, portals, smokes, grid)
    if '--paint' in sys.argv:
        godot = os.environ.get('GODOT', 'godot')
        subprocess.run([godot, '--headless', '--path', GAME, 'res://tools/world_map/paint.tscn', '--',
                        'map=res://world/overworld_01/world_map.txt', 'scene=res://world/overworld_01/world_map.tscn'],
                       check=True)


if __name__ == '__main__':
    main()
