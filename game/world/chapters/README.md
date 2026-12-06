# Story chapters

Chapters 3 to 9 of the game (see `design/game.md`), each a chain of single-screen rooms built from
ASCII maps by `tools/challenge_rooms/build.py`, the same builder as the challenge rooms. This is the
**skeleton**: plain rooms with no art and placeholder story, so the whole game can be played from
the village to the ending. Chapters are finished one at a time later.

| Folder | Chapter | Mechanics | Portal on the world map | Opens after |
|---|---|---|---|---|
| `03_old_fort` | The old fort | flip blocks, switches, the boomerang | `OldFortPortal` | broken bridge |
| `04_mountain_pass` | The mountain pass | wind, gusts, crystals | `MountainPassPortal` | interlude |
| `05_dig_site` | The dig site | zip movers (carts, lifts), falling blocks | `DigSitePortal` | mountain pass |
| `06_sunken_ruins` | The sunken ruins | darkness, starry blocks | `SunkenRuinsPortal` | dig site |
| `07_dying_north` | The dying north | fading blocks | `DyingNorthPortal` | dig site |
| `08_storm_peak` | The storm peak | gusts, wood walls, the boomerang's pull | `StormPeakPortal` | dig site |
| `09_inside_the_mountain` | Inside the mountain | everything, then no emblems | `InsideTheMountainPortal` | 6, 7 and 8 |

The interlude is not a chapter: `world_01/hometown/Hometown.cs` plays `interlude.dialogue` the first
time Hink comes home after the old fort.

## Playing

Run a chapter's `chapter.tscn` directly (F6). Tab and Shift+Tab skip rooms. From the game, walk into
the chapter's portal on the world map; portals show up once the chapters before are done (the
`Requires` export of `BlockingPortal`). Done chapters are saved in `ChaptersState`; replaying one
skips its story.

## A chapter folder

```
NN_name/
  chapter.txt         settings (below); the chapter id is the folder name after NN_
  chapter.dialogue    the story: titles intro, outro, and each room's story
  rooms/NN_name.txt   the rooms, played in file name order
  chapter.tscn        built, don't edit
  chapter_map.txt     built, don't edit
```

`chapter.txt`:

```
; title: The old fort
; skills: double_jump wall_jump climb dash      emblems Hink has in this chapter
; music: WhisperingShadows                      a Tracks.Track name
; exit_portal: OldFortPortal                    where the exit leads on the world map
; entry_portal: OldFortPortal                   where walking back out of the first room leads
                                                (default: exit_portal)
; color: 0.27 0.29 0.36                         background colour
; ending                                        the last chapter: end screen after the outro
```

Skills: `double_jump`, `wall_jump`, `climb`, `dash`, `boomerang`, `boomerang_pull`.

The room format is the challenge rooms' (see `world/challenges/README.md`), with these additions:

```
; story: armory          plays this dialogue title the first time Hink enters the room
; grant: boomerang       gives an emblem after the story; "none" takes every emblem away (the seal)
; wind: -35              wind in px/s, pushing Hink (negative: to the left)
; gusts: 1.5 1.5         the wind blows for 1.5 s, then is calm for 1.5 s
; dark                   only a light around Hink
```

New characters: `W` wooden wall (the boomerang sticks in it), `f` and `h` fading blocks (solid for
2 s, gone for 1.5 s; `h` is in the opposite phase).

Walking back out through the first room's entry leaves the chapter (not done) to `entry_portal` on
the map: the builder puts an `Entrance` area just outside that opening. The last room's exit is the
chapter's exit: it plays `outro`, marks the chapter done and goes to the
world map. The builder checks that the dialogue titles exist; import the project after editing a
`.dialogue` file (`Godot --headless --import`) or the game uses the old one.

Rebuild a chapter (from `game/`):

```sh
GODOT=/path/to/Godot python3 tools/challenge_rooms/build.py world/chapters/03_old_fort --paint
```

## Playtests

Every room has a route, `tools/playtest/routes/chapterNN_*.route`. A `chapters id ...` line marks
chapters done before the route starts: use the chapter's own id to skip its story, and earlier ids so
the world map portals exist. The last room's route goes through the exit and checks where Hink comes
out on the map.
