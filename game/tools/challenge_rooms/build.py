#!/usr/bin/env python3
"""
Builds a scene of rooms from ASCII room maps: the challenge rooms (world/challenges/rooms/*.txt), or a
story chapter (world/chapters/NN_name/rooms/*.txt, see world/chapters/README.md).

    python3 tools/challenge_rooms/build.py            # from game/: writes the scene and the map
    GODOT=/path/to/Godot python3 tools/challenge_rooms/build.py --paint   # ...and paints the tiles
    python3 tools/challenge_rooms/build.py --dry      # only check the rooms and print where they are
    python3 tools/challenge_rooms/build.py world/chapters/03_old_fort --paint   # a chapter

The rooms are placed one after the other, in file name order: each room's entry opening is put
against the previous room's exit opening. Writes world/challenges/challenge_rooms.tscn (all nodes)
and world/challenges/challenge_rooms_map.txt (all rooms in one map, entities removed), which the
tile tool then paints. See world/challenges/README.md for the room file format.
"""
import glob
import os
import subprocess
import sys

GAME = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..'))
ROOMS_DIR = os.path.join(GAME, 'world', 'challenges', 'rooms')
SCENE = os.path.join(GAME, 'world', 'challenges', 'challenge_rooms.tscn')
MAP = os.path.join(GAME, 'world', 'challenges', 'challenge_rooms_map.txt')
TILE = 8

TILE_CHARS = set('#bSM^v<>')
ENTITY_CHARS = set('@c=wjrukgEzZFD*Wfh')

# A chapter's settings (world/chapters/NN_name/chapter.txt), or None for the challenge rooms.
CHAPTER = None
SKILLS = {'double_jump', 'wall_jump', 'climb', 'dash', 'boomerang', 'boomerang_pull', 'none'}


def res_path(path):
    return 'res://' + os.path.relpath(path, GAME).replace(os.sep, '/')


def read_chapter(folder):
    """The chapter.txt settings: id, title, skills, music, exit_portal, entry_portal, color, ending."""
    c = {'dir': folder, 'id': os.path.basename(folder).split('_', 1)[1], 'title': '', 'skills': [],
         'music': 'HinkTheGame', 'exit_portal': '', 'entry_portal': '', 'color': '0.13 0.15 0.22',
         'ending': False}
    for line in open(os.path.join(folder, 'chapter.txt'), encoding='utf-8').read().splitlines():
        if not line.startswith(';'):
            continue
        key, _, value = line[1:].strip().partition(':')
        key, value = key.strip(), value.strip()
        if key == 'skills':
            c['skills'] = value.split()
            for sk in c['skills']:
                if sk not in SKILLS:
                    sys.exit(f'chapter.txt: unknown skill {sk}')
        elif key == 'ending':
            c['ending'] = True
        elif key in c:
            c[key] = value
        else:
            sys.exit(f'chapter.txt: unknown setting {key}')
    c['entry_portal'] = c['entry_portal'] or c['exit_portal']
    c['dialogue'] = os.path.join(folder, 'chapter.dialogue')
    titles = set()
    if os.path.exists(c['dialogue']):
        for line in open(c['dialogue'], encoding='utf-8').read().splitlines():
            if line.startswith('~ '):
                titles.add(line[2:].strip())
    c['titles'] = titles
    return c


class Room:
    def __init__(self, path):
        self.file = os.path.basename(path)
        self.name = 'Room' + self.file.split('_')[0]
        self.title = self.file
        self.entry = None
        self.exit = None
        self.no_dash = False
        self.story = ''
        self.grant = ''
        self.wind = 0.0
        self.gusts = (0.0, 0.0)
        self.dark = False
        rows = []
        for line in open(path).read().splitlines():
            if line.startswith(';'):
                key, _, value = line[1:].strip().partition(':')
                key, value = key.strip(), value.strip()
                if key == 'title':
                    self.title = value
                elif key in ('entry', 'exit'):
                    side, at = value.split()
                    setattr(self, key, (side, int(at)))
                elif key == 'no_dash':
                    self.no_dash = True
                elif key == 'story':
                    self.story = value
                elif key == 'grant':
                    if value not in SKILLS:
                        sys.exit(f'{self.file}: unknown skill {value}')
                    self.grant = value
                elif key == 'wind':
                    self.wind = float(value)
                elif key == 'gusts':
                    on, off = value.split()
                    self.gusts = (float(on), float(off))
                elif key == 'dark':
                    self.dark = True
                else:
                    sys.exit(f'{self.file}: unknown setting {key}')
            elif line.strip():
                rows.append(line)
        self.h = len(rows)
        self.w = len(rows[0])
        for i, r in enumerate(rows):
            if len(r) != self.w:
                sys.exit(f'{self.file}: row {i} is {len(r)} wide, expected {self.w}')
            for ch in r:
                if ch != '.' and ch not in TILE_CHARS and ch not in ENTITY_CHARS:
                    sys.exit(f'{self.file}: unknown character {ch!r} in row {i}')
        self.rows = rows
        self.ox = self.oy = 0

    def at(self, x, y):
        return self.rows[y][x]

    def opening(self, side, at):
        """The three cells of an opening, in room coordinates."""
        if side in ('left', 'right'):
            x = 0 if side == 'left' else self.w - 1
            return [(x, at + i) for i in range(3)]
        y = 0 if side == 'top' else self.h - 1
        return [(at + i, y) for i in range(3)]


def place(rooms):
    for prev, room in zip(rooms, rooms[1:]):
        if not prev.exit or not room.entry:
            sys.exit(f'{prev.file} needs an exit and {room.file} an entry')
        (es, ea), (ns, na) = prev.exit, room.entry
        pairs = {('right', 'left'), ('left', 'right'), ('top', 'bottom'), ('bottom', 'top')}
        if (es, ns) not in pairs:
            sys.exit(f'{prev.file} exits {es} but {room.file} is entered from {ns}')
        if es == 'right':
            room.ox, room.oy = prev.ox + prev.w, prev.oy + ea - na
        elif es == 'left':
            room.ox, room.oy = prev.ox - room.w, prev.oy + ea - na
        elif es == 'top':
            room.ox, room.oy = prev.ox + ea - na, prev.oy - room.h
        else:
            room.ox, room.oy = prev.ox + ea - na, prev.oy + prev.h
        for (x, y) in prev.opening(es, ea):
            if prev.at(x, y) != '.':
                sys.exit(f'{prev.file}: exit cell {x},{y} is not open')
        for (x, y) in room.opening(ns, na):
            if room.at(x, y) not in '.@':
                sys.exit(f'{room.file}: entry cell {x},{y} is not open')
    for i, a in enumerate(rooms):
        for b in rooms[i + 1:]:
            if a.ox < b.ox + b.w and b.ox < a.ox + a.w and a.oy < b.oy + b.h and b.oy < a.oy + a.h:
                sys.exit(f'{a.file} and {b.file} overlap')


def rects(room, ch):
    """Cells with ch, merged greedily into rectangles: (x, y, w, h) in room cells."""
    used = set()
    out = []
    for y in range(room.h):
        for x in range(room.w):
            if room.at(x, y) != ch or (x, y) in used:
                continue
            w = 1
            while x + w < room.w and room.at(x + w, y) == ch and (x + w, y) not in used:
                w += 1
            h = 1
            while y + h < room.h and all(room.at(x + i, y + h) == ch and (x + i, y + h) not in used
                                         for i in range(w)):
                h += 1
            for yy in range(y, y + h):
                for xx in range(x, x + w):
                    used.add((xx, yy))
            out.append((x, y, w, h))
    return out


def runs(room, ch):
    """Horizontal runs of ch: (x, y, length)."""
    out = []
    for y in range(room.h):
        x = 0
        while x < room.w:
            if room.at(x, y) == ch:
                start = x
                while x < room.w and room.at(x, y) == ch:
                    x += 1
                out.append((start, y, x - start))
            else:
                x += 1
    return out


def cells(room, ch):
    return [(x, y) for y in range(room.h) for x in range(room.w) if room.at(x, y) == ch]


def write_map(rooms):
    minx = min(r.ox for r in rooms)
    miny = min(r.oy for r in rooms)
    maxx = max(r.ox + r.w for r in rooms)
    maxy = max(r.oy + r.h for r in rooms)
    grid = [['.'] * (maxx - minx) for _ in range(maxy - miny)]
    for r in rooms:
        for y, row in enumerate(r.rows):
            for x, ch in enumerate(row):
                if ch in TILE_CHARS:
                    grid[r.oy + y - miny][r.ox + x - minx] = ch
    with open(MAP, 'w') as f:
        f.write('\n'.join(''.join(row) for row in grid) + '\n')
    return minx, miny


def v2(x, y):
    return f'Vector2({x:g}, {y:g})'


def write_scene(rooms):
    root_script = 'res://world/chapters/Chapter.cs' if CHAPTER else 'res://world/challenges/ChallengeRooms.cs'
    ext = [
        ('Script', root_script, None),
        ('TileSet', 'res://tilesets/Platform01.tres', 'uid://ppgp41y1bsbf'),
        ('PackedScene', 'res://src/features/camera/camera.tscn', 'uid://bidfps3q756ep'),
        ('PackedScene', 'res://src/features/rooms/room.tscn', 'uid://b1dm5eit0mavg'),
        ('PackedScene', 'res://src/features/checkpoint/checkpoint.tscn', 'uid://bb1280skluxxx'),
        ('PackedScene', 'res://src/features/portals/portal_area.tscn', 'uid://dwxvfn64khsas'),
        ('PackedScene', 'res://entities/jumpy-bat/jumpy_bat.tscn', 'uid://bpm40kcqmyhmd'),
        ('PackedScene', 'res://entities/crumbling_platform/crumbling_platform.tscn', None),
        ('PackedScene', 'res://entities/jump-pad/jump_pad.tscn', 'uid://biqtwkwr7uutq'),
        ('Script', 'res://entities/challenge/DashCrystal.cs', None),
        ('Script', 'res://entities/challenge/FlipBlock.cs', None),
        ('Script', 'res://entities/challenge/TouchSwitch.cs', None),
        ('Script', 'res://entities/challenge/SwitchGate.cs', None),
        ('Script', 'res://entities/challenge/GoalFlag.cs', None),
        ('Script', 'res://entities/challenge/ZipMover.cs', None),
        ('Script', 'res://entities/challenge/FallingBlock.cs', None),
        ('Script', 'res://entities/challenge/DashBlock.cs', None),
        ('Script', 'res://entities/challenge/Berry.cs', None),
        ('Script', 'res://entities/challenge/WoodWall.cs', None),
        ('Script', 'res://entities/challenge/FadingBlock.cs', None),
    ]
    if CHAPTER and os.path.exists(CHAPTER['dialogue']):
        ext.append(('Resource', res_path(CHAPTER['dialogue']), None))
    ids = {}
    out = ['[gd_scene format=3]', '']
    for i, (kind, path, uid) in enumerate(ext, 1):
        ids[path] = f'{i}_res'
        u = f' uid="{uid}"' if uid else ''
        out.append(f'[ext_resource type="{kind}"{u} path="{path}" id="{i}_res"]')
    out.append('')

    def res(path):
        return f'ExtResource("{ids[path]}")'

    shapes = {}

    def shape(w, h):
        key = f'Shape_{w:g}x{h:g}'
        if key not in shapes:
            shapes[key] = (w, h)
        return f'SubResource("{key}")'

    nodes = []
    titles = ', '.join('"' + r.title.replace('"', '') + '"' for r in rooms)
    no_dash = ', '.join(str(i) for i, r in enumerate(rooms) if r.no_dash)
    def strings(values):
        return 'PackedStringArray(' + ', '.join('"' + v.replace('"', '') + '"' for v in values) + ')'

    def floats(values):
        return 'PackedFloat32Array(' + ', '.join(f'{v:g}' for v in values) + ')'

    if CHAPTER:
        c = CHAPTER
        for r in rooms:
            if r.story and r.story not in c['titles']:
                sys.exit(f'{r.file}: story {r.story} is not a title in chapter.dialogue')
        for t in ('intro', 'outro'):
            if t not in c['titles']:
                sys.exit(f'chapter.dialogue has no ~ {t}')
        if not rooms[-1].exit:
            sys.exit(f'{rooms[-1].file}: the last room of a chapter needs an exit')
        header = [
            f'[node name="Chapter" type="Node2D" groups=["platformers"]]',
            f'script = {res(root_script)}',
            f'ChapterId = "{c["id"]}"',
            f'Title = "{c["title"]}"',
            f'Skills = {strings(c["skills"])}',
            f'Music = {TRACKS.index(c["music"])}',
        ]
        if os.path.exists(c['dialogue']):
            header.append(f'Dialogue = {res(res_path(c["dialogue"]))}')
        header += [
            f'ExitPortal = "{c["exit_portal"]}"',
            f'EntryPortal = "{c["entry_portal"]}"',
            f'Ending = {"true" if c["ending"] else "false"}',
            f'RoomTitles = PackedStringArray({titles})',
            f'RoomStories = {strings([r.story for r in rooms])}',
            f'RoomGrants = {strings([r.grant for r in rooms])}',
            f'RoomWind = {floats([r.wind for r in rooms])}',
            f'RoomGustOn = {floats([r.gusts[0] for r in rooms])}',
            f'RoomGustOff = {floats([r.gusts[1] for r in rooms])}',
            f'DarkRooms = PackedInt32Array({", ".join(str(i) for i, r in enumerate(rooms) if r.dark)})',
            f'NoDashRooms = PackedInt32Array({no_dash})',
            '',
        ]
    else:
        header = [
            '[node name="ChallengeRooms" type="Node2D" groups=["platformers"]]',
            f'script = {res(root_script)}',
            f'RoomTitles = PackedStringArray({titles})',
            f'NoDashRooms = PackedInt32Array({no_dash})',
            '',
        ]
    color = CHAPTER['color'].split() if CHAPTER else ['0.13', '0.15', '0.22']
    nodes += header + [
        f'[node name="Camera" parent="." instance={res("res://src/features/camera/camera.tscn")}]',
        '',
        '[node name="Background" type="CanvasLayer" parent="."]',
        'layer = -10',
        '',
        '[node name="Color" type="ColorRect" parent="Background"]',
        'anchors_preset = 15',
        'anchor_right = 1.0',
        'anchor_bottom = 1.0',
        'grow_horizontal = 2',
        'grow_vertical = 2',
        f'color = Color({color[0]}, {color[1]}, {color[2]}, 1)',
        '',
    ]
    for layer in ('Ground', 'Spikes'):
        nodes += [
            f'[node name="{layer}" type="TileMapLayer" parent="."]',
            'tile_map_data = PackedByteArray("AAA=")',
            f'tile_set = {res("res://tilesets/Platform01.tres")}',
            '',
        ]

    nodes += ['[node name="Rooms" type="Node2D" parent="."]', '']
    nodes += ['[node name="Mechanics" type="Node2D" parent="."]', '']

    first_spawn = None
    for r in rooms:
        px, py = r.ox * TILE, r.oy * TILE
        nodes += [
            f'[node name="{r.name}" parent="Rooms" instance={res("res://src/features/rooms/room.tscn")}]',
            '',
            f'[node name="CollisionShape2D" type="CollisionShape2D" parent="Rooms/{r.name}"]',
            f'position = {v2(px + r.w * TILE / 2, py + r.h * TILE / 2)}',
            f'shape = {shape(r.w * TILE, r.h * TILE)}',
            '',
        ]
        spawns = cells(r, '@')
        if len(spawns) != 1:
            sys.exit(f'{r.file}: needs exactly one @ (the checkpoint), found {len(spawns)}')
        sx, sy = spawns[0]
        cp = (px + sx * TILE + 4, py + sy * TILE + 4)
        first_spawn = first_spawn or cp
        nodes += [
            f'[node name="Checkpoint" parent="Rooms/{r.name}" instance={res("res://src/features/checkpoint/checkpoint.tscn")}]',
            f'position = {v2(*cp)}',
            '',
            f'[node name="CollisionShape2D" type="CollisionShape2D" parent="Rooms/{r.name}/Checkpoint"]',
            f'position = {v2(0, -12)}',
            f'shape = {shape(16, 40)}',
            '',
        ]

        m = f'Mechanics/{r.name}'
        nodes += [f'[node name="{r.name}" type="Node2D" parent="Mechanics"]', '']

        def center(x, y):
            return px + x * TILE + 4, py + y * TILE + 4

        for i, (x, y) in enumerate(cells(r, 'c'), 1):
            nodes += [f'[node name="Crystal{i}" type="Node2D" parent="{m}"]',
                      f'position = {v2(*center(x, y))}',
                      f'script = {res("res://entities/challenge/DashCrystal.cs")}', '']
        for i, (x, y, n) in enumerate(runs(r, '='), 1):
            nodes += [f'[node name="Planks{i}" parent="{m}" instance={res("res://entities/crumbling_platform/crumbling_platform.tscn")}]',
                      f'position = {v2(px + x * TILE, py + y * TILE)}',
                      f'Width = {n}', '']
        for i, (x, y) in enumerate(cells(r, 'w'), 1):
            nodes += [f'[node name="Bat{i}" parent="{m}" instance={res("res://entities/jumpy-bat/jumpy_bat.tscn")}]',
                      f'position = {v2(*center(x, y))}', '']
        for i, (x, y) in enumerate(cells(r, 'j'), 1):
            # The pad's base is 8 px below its origin: stand it on the floor below the cell.
            nodes += [f'[node name="JumpPad{i}" parent="{m}" instance={res("res://entities/jump-pad/jump_pad.tscn")}]',
                      f'position = {v2(px + x * TILE + 4.5, py + y * TILE)}',
                      'power = 250', '']
        for ch, red in (('r', 'true'), ('u', 'false')):
            for i, (x, y, w, h) in enumerate(rects(r, ch), 1):
                nodes += [f'[node name="{"Red" if red == "true" else "Blue"}{i}" type="Node2D" parent="{m}"]',
                          f'position = {v2(px + x * TILE, py + y * TILE)}',
                          f'script = {res("res://entities/challenge/FlipBlock.cs")}',
                          f'Size = {v2(w * TILE, h * TILE)}',
                          f'Red = {red}', '']
        for i, (x, y) in enumerate(cells(r, 'k'), 1):
            nodes += [f'[node name="Switch{i}" type="Node2D" parent="{m}"]',
                      f'position = {v2(*center(x, y))}',
                      f'script = {res("res://entities/challenge/TouchSwitch.cs")}', '']
        for i, (x, y, w, h) in enumerate(rects(r, 'g'), 1):
            nodes += [f'[node name="Gate{i}" type="Node2D" parent="{m}"]',
                      f'position = {v2(px + x * TILE, py + y * TILE)}',
                      f'script = {res("res://entities/challenge/SwitchGate.cs")}',
                      f'Size = {v2(w * TILE, h * TILE)}', '']
        zips, ends = rects(r, 'z'), rects(r, 'Z')
        if len(zips) != len(ends):
            sys.exit(f'{r.file}: {len(zips)} zip movers (z) but {len(ends)} track ends (Z)')
        for i, (x, y, w, h) in enumerate(zips, 1):
            # Each zip mover goes to the nearest free track end of the same size, in its row or column.
            same = [e for e in ends if e[2] == w and e[3] == h and (e[0] == x or e[1] == y)]
            if not same:
                sys.exit(f'{r.file}: no track end (Z) the size of the zip mover at {x},{y}')
            e = min(same, key=lambda e: (e[0] - x) ** 2 + (e[1] - y) ** 2)
            ends.remove(e)
            nodes += [f'[node name="Zip{i}" type="Node2D" parent="{m}"]',
                      f'position = {v2(px + x * TILE, py + y * TILE)}',
                      f'script = {res("res://entities/challenge/ZipMover.cs")}',
                      f'Size = {v2(w * TILE, h * TILE)}',
                      f'Target = {v2((e[0] - x) * TILE, (e[1] - y) * TILE)}', '']
        for i, (x, y, w, h) in enumerate(rects(r, 'F'), 1):
            nodes += [f'[node name="Falling{i}" type="Node2D" parent="{m}"]',
                      f'position = {v2(px + x * TILE, py + y * TILE)}',
                      f'script = {res("res://entities/challenge/FallingBlock.cs")}',
                      f'Size = {v2(w * TILE, h * TILE)}', '']
        for i, (x, y, w, h) in enumerate(rects(r, 'D'), 1):
            nodes += [f'[node name="DashBlock{i}" type="Node2D" parent="{m}"]',
                      f'position = {v2(px + x * TILE, py + y * TILE)}',
                      f'script = {res("res://entities/challenge/DashBlock.cs")}',
                      f'Size = {v2(w * TILE, h * TILE)}', '']
        for i, (x, y, w, h) in enumerate(rects(r, 'W'), 1):
            nodes += [f'[node name="Wood{i}" type="Node2D" parent="{m}"]',
                      f'position = {v2(px + x * TILE, py + y * TILE)}',
                      f'script = {res("res://entities/challenge/WoodWall.cs")}',
                      f'Size = {v2(w * TILE, h * TILE)}', '']
        for ch, opposite in (('f', 'false'), ('h', 'true')):
            for i, (x, y, w, h) in enumerate(rects(r, ch), 1):
                nodes += [f'[node name="Fading{"B" if opposite == "true" else "A"}{i}" type="Node2D" parent="{m}"]',
                          f'position = {v2(px + x * TILE, py + y * TILE)}',
                          f'script = {res("res://entities/challenge/FadingBlock.cs")}',
                          f'Size = {v2(w * TILE, h * TILE)}',
                          f'Opposite = {opposite}', '']
        for i, (x, y) in enumerate(cells(r, '*'), 1):
            nodes += [f'[node name="Berry{i}" type="Node2D" parent="{m}"]',
                      f'position = {v2(*center(x, y))}',
                      f'script = {res("res://entities/challenge/Berry.cs")}', '']
        for i, (x, y) in enumerate(cells(r, 'E'), 1):
            gx, gy = px + x * TILE + 4, py + y * TILE + 8
            nodes += [f'[node name="Goal" type="Area2D" parent="{m}"]',
                      f'position = {v2(gx, gy)}',
                      'collision_layer = 0', '',
                      f'[node name="CollisionShape2D" type="CollisionShape2D" parent="{m}/Goal"]',
                      f'position = {v2(0, -12)}',
                      f'shape = {shape(16, 24)}', '',
                      f'[node name="Flag" type="Node2D" parent="{m}/Goal"]',
                      f'script = {res("res://entities/challenge/GoalFlag.cs")}', '']
            nodes.append(f'@connect body_entered {m}/Goal OnPlayerReachedGoal')

    # The level is entered at the first room's checkpoint. The portal has no shape: never an exit.
    nodes += [f'[node name="StartPortal" parent="." instance={res("res://src/features/portals/portal_area.tscn")}]',
              f'position = {v2(*first_spawn)}', '']

    if CHAPTER:
        # The chapter ends at the last room's exit opening: an area over its three cells.
        last = rooms[-1]
        side, at = last.exit
        cx = [x for x, _ in last.opening(side, at)]
        cy = [y for _, y in last.opening(side, at)]
        x0, y0 = (last.ox + min(cx)) * TILE, (last.oy + min(cy)) * TILE
        w, h = (max(cx) - min(cx) + 1) * TILE, (max(cy) - min(cy) + 1) * TILE
        nodes += ['[node name="Exit" type="Area2D" parent="."]',
                  f'position = {v2(x0 + w / 2, y0 + h / 2)}',
                  'collision_layer = 0', '',
                  '[node name="CollisionShape2D" type="CollisionShape2D" parent="Exit"]',
                  f'shape = {shape(w, h)}', '']
        nodes.append('@connect body_entered Exit OnPlayerReachedExit')

        # Walking back out through the first room's entry leads back to the map. The area is just outside
        # the opening and reaches down, so it catches Hink as he drops out of it.
        first = rooms[0]
        side, at = first.entry
        cx = [x for x, _ in first.opening(side, at)]
        cy = [y for _, y in first.opening(side, at)]
        dx, dy = {'left': (-2, 0), 'right': (1, 0), 'top': (0, -2), 'bottom': (0, 1)}[side]
        x0, y0 = (first.ox + min(cx) + dx) * TILE, (first.oy + min(cy) + dy) * TILE
        if side in ('left', 'right'):
            w, h = 2 * TILE, 9 * TILE
        else:
            w, h = 3 * TILE, 2 * TILE
        nodes += ['[node name="Entrance" type="Area2D" parent="."]',
                  f'position = {v2(x0 + w / 2, y0 + h / 2)}',
                  'collision_layer = 0', '',
                  '[node name="CollisionShape2D" type="CollisionShape2D" parent="Entrance"]',
                  f'shape = {shape(w, h)}', '']
        nodes.append('@connect body_entered Entrance OnPlayerLeftByEntrance')

    for key, (w, h) in shapes.items():
        out += [f'[sub_resource type="RectangleShape2D" id="{key}"]', f'size = {v2(w, h)}', '']

    connections = []
    for n in nodes:
        if n.startswith('@connect'):
            _, sig, path, method = n.split()
            connections.append(f'[connection signal="{sig}" from="{path}" to="." method="{method}"]')
        else:
            out.append(n)
    out += connections
    with open(SCENE, 'w') as f:
        f.write('\n'.join(out).rstrip('\n') + '\n')


TRACKS = ['EarlyMorning', 'HinkTheGame', 'SoftBall', 'WhisperingShadows', 'VillageAttack', 'Underground']


def main():
    global ROOMS_DIR, SCENE, MAP, CHAPTER
    folders = [a for a in sys.argv[1:] if not a.startswith('--')]
    if folders:
        folder = os.path.normpath(os.path.join(GAME, folders[0]))
        CHAPTER = read_chapter(folder)
        if CHAPTER['music'] not in TRACKS:
            sys.exit(f'chapter.txt: unknown music {CHAPTER["music"]} (one of {", ".join(TRACKS)})')
        ROOMS_DIR = os.path.join(folder, 'rooms')
        SCENE = os.path.join(folder, 'chapter.tscn')
        MAP = os.path.join(folder, 'chapter_map.txt')
    paths = sorted(glob.glob(os.path.join(ROOMS_DIR, '*.txt')))
    rooms = [Room(p) for p in paths]
    place(rooms)
    if '--dry' not in sys.argv:
        minx, miny = write_map(rooms)
        write_scene(rooms)
    for r in rooms:
        print(f'{r.name}  {r.title:20} cells {r.ox},{r.oy}  px {r.ox * TILE},{r.oy * TILE}  {r.w}x{r.h}')
    if '--paint' in sys.argv:
        godot = os.environ.get('GODOT', 'godot')
        ops = f'map:{minx},{miny}:{res_path(MAP)};save_all'
        subprocess.run([godot, '--headless', '--path', GAME, 'res://tools/tiles/tile_tool.tscn', '--',
                        f'scene={res_path(SCENE)}', f'ops={ops}'], check=True)


if __name__ == '__main__':
    main()
