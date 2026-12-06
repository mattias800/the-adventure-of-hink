# The Adventure of Hink — notes for agents

A 2D pixel-art platformer with a top-down world map, built in Godot with C#.
Hobby project, far from release.

**Keep this file up to date.** When you learn something non-obvious about this
project (a gotcha, a convention, a mechanic's numbers, a way to test, a
decision the owner made), add it here in the same session. Fix or delete
anything here that turns out to be wrong. Keep entries short and factual.

## Engine and tooling

- Godot **4.8 RC 1** (.NET build), C# on **.NET 10** (`net10.0`, `Godot.NET.Sdk/4.8.0-rc.1`).
- The owner prefers the newest Godot build, betas and RCs included. When upgrading,
  target the latest pre-release and bump `Godot.NET.Sdk` in `game/The-adventure-of-hink.csproj`
  to match. Check GodotSharp's NuGet nuspec for the required .NET version.
- The editor is installed at `/Applications/Godot_mono.app` (binary: `Contents/MacOS/Godot`) on the
  owner's Mac. On their Windows PC it is in `~/Downloads/Godot_v4.8-rc1_mono_win64/` (use the
  `_console.exe` to see output), and the .NET 10 SDK is a per-user install in
  `%LOCALAPPDATA%\Microsoft\dotnet`: set `DOTNET_ROOT` to it and put it first on `PATH` for builds
  and Godot runs.
- On Windows, a Godot import rewrites many `.import` files with LF endings and git then lists them
  as modified with no content change. `git add -u` (or `git status` after it) clears that.
- In PowerShell, `--` is swallowed when passed straight to a script. Build an argument array
  and splat it (`& $godot @args`) to pass `-- key=value` user args to Godot.
- The Godot project is in `game/`, not the repo root.
- Build C#: `cd game && dotnet build`. There are about 11 old warnings; 0 errors is the bar.
- Controls (`project.godot` input map): keyboard arrows/WASD, Space jump, Z dash, X grab, C interact,
  V throw. Gamepad: A jump, X dash, Y interact, right trigger grab, B or right bumper throw. Give every
  new action a gamepad button too.
- Addon: Dialogue Manager 4.2.0 (`game/addons/dialogue_manager`). See "Dialogue" below.
- Design notes from the owner: `game/journey.txt` (story beats) and `game/ideas.txt` (ideas).
- The whole-game plan is `game/design/game.md`: a proposal (structure, story, abilities, regions)
  with open questions for the owner. Read it before designing new chapters; update it as decisions are made.
- The work backlog is in GitHub issues (`gh issue list`). When the owner asks for issues only,
  create them and do not implement.
- Music: tracks are listed in `game/autoloads/Tracks.cs`, with an `AudioStreamPlayer` each in
  `autoloads/music_manager.tscn`, and played with `MusicManager.PlayTrack` from a level's `_Ready`.
  The owner suggests making new music with Solmara. Its AI generator may not be built in; then
  compose with its built-in synths (MIDI tracks, `write_notes`). Sources go in `music-src/`
  (see its README). For a seamless loop set `loop=true`, `bpm` and `beat_count` in the mp3's
  `.import`: Godot then wraps at the last beat, not at the file end.
- Hometown's music depends on state: `SoftBall`, `VillageAttack` once `WellIsOpen`, and
  `Underground` below the well (switched by the camera triggers in `Hometown.cs`).

## Verifying changes without a window

- **Dev tools** in `game/tools/` (see `game/tools/README.md`): a playtest bot that plays levels
  with scripted input and searches for maneuvers (`reach`) or proves a spot can't be reached
  (`unreachable`), a level renderer (PNG with rooms, checkpoints and non-climbable tiles
  marked) and a tile tool (ASCII dump, paint stone/terrain, writes back one line).
  Run all playtests: `GODOT=... game/tools/playtest/run_routes.sh`. Add a route for every level
  change, and an `unreachable` check for every skip you close.
- Never use `Engine.TimeScale` to speed up simulations: Godot multiplies the physics delta by it,
  so physics changes. Headless runs with `--fixed-fps 60` are already as fast as the machine allows.

- Full import: `Godot --headless --import --path game`. This does **not** report scenes that
  fail to parse. To catch those, load every `.tscn` with `ResourceLoader.load` in a throwaway
  scene and list the ones that return null (all 106 loaded as of the Godot 4.8 upgrade).
- Run a scene: `Godot --headless --quit-after 100000 --path game res://some/scene.tscn`.
  Leak warnings ("ObjectDB instances leaked", "RID ... leaked", "resources still in use")
  at exit are noise.
- For checks, write a throwaway scene and script in a folder like `game/_check/`, run it,
  then **delete the folder** (also its generated `.uid` files). Never commit it.
- The `GameManager` autoload quits the game unless the current scene's root is in group
  `platformers` or `overworlds`. Give a throwaway scene's root one of those groups.
- Headless frames run much faster than real time. Wait with `create_timer(...)`, not frame counts,
  for anything time-based (typing text, animations).
- To render a level to PNG (to check geometry), run without `--headless`, put the level in a
  `SubViewport` with a `Camera2D`, and save `vp.get_texture().get_image()` after
  `RenderingServer.frame_post_draw`.
- Simulate a click on the dialogue balloon by emitting `gui_input` with an
  `InputEventMouseButton` on its `%Balloon` control. The first click while text is typing
  skips the typing.

## Architecture

- Autoloads (see `game/project.godot`): `GameManager` (scene loading, spawning, respawn),
  `GameStateManager`, `CameraManager`, `CutsceneManager` (dialogue and transitions),
  `MusicManager`, `UiManager`, `DialogueManager` (addon), `DialogueStateHelper`,
  `DialogueState`, `GameSaveSlotManager`.
- The **player node is a child of the `GameManager` autoload** and lives for the whole session.
  `GameManager.AfterLoadingNewScene` moves it to a portal's or checkpoint's spawn position
  and switches between the platform and overworld controllers.
- **`GameStateManager.GameState` is replaced when a save slot loads.** Never cache a reference
  to `GameState` or any part of it (such as `PlayerSkillsState`) in a long-lived node; read it
  through `GameStateManager` each time. This caused "skills don't work after loading a save".
- Godot runs a child's `_Ready` before its parent's. If a parent configures a child in its own
  `_Ready` (as `Emerald` sets its `Collectible`'s `Instance`), the child must defer anything that
  depends on that config (`CallDeferred`).
- Game state classes are plain C# (JSON-serialized), not `GodotObject`s, so GDScript can't
  read them. Dialogue reaches them through `DialogueStateHelper` (C#) and
  `dialogue_state.gd`.
- Stages are listed in `game/world/Stages.cs` (the `Stage` enum and map labels). Stages are
  stored as numbers (`NextStage = 10` in scenes, the last stage in saves): add new ones at the end.
- A level whose root script has `OnPlayerEnterScene()` gets it called after the player is placed;
  use it for a cutscene on entry (`BrokenBridge.cs`, `Overworld01.cs`).
- Scenes must have a root in group `platformers` (side-view levels) or `overworlds` (world map).

## Dialogue (Dialogue Manager 4.x)

- `.dialogue` files call functions on `DialogueState` without a prefix. This works because
  `dialogue_manager/runtime/state_autoload_shortcuts` lists `DialogueState`. The 2.x key
  `general/states` no longer works.
- The custom balloon is `game/src/features/dialogue/Balloon.tscn` with `DialogueBalloon.cs`.
  A C# balloon must use the C# `DialogueLabel` and `DialogueResponsesMenu` nodes
  (`addons/dialogue_manager/nodes/...`). The GDScript ones can't read C# `DialogueLine`s.
- `CutsceneManager.PlayDialogueResource` awaits the addon's `dialogue_ended` signal.
  Short lines can be built at runtime with `create_resource_from_text`.
- Writing dialogue (owner's rule): mostly light-hearted, but when something serious happens there are
  **no jokes**; characters react like normal people would. Light-hearted means natural, not only
  jokes: people tease, are loving, angry or annoyed, like friends do. Every line should fit the
  moment and the relationship and be relevant to what is happening. Hink's family is **Grandpa** (not a father,
  despite `journey.txt`), and abilities are called **emblems** in dialogue.
- The dialogue balloon shows at the bottom; set `DialogueBalloon.ShowAtTop` while a line would
  cover what it talks about (reset it after).
- An `Interactible` with `PromptText` shows that text (e.g. "Push") in a bubble instead of the
  speech bubble. The owner does not want the key shown ("C: ").

## Levels and tiles

- Tiles are 8×8 px. Side-view levels draw on a `Ground` `TileMapLayer` (terrain set 0:
  `Ground`, `Grass`, `Bridge`).
- Wall grab, climb, wall slide and wall jump only work on tiles whose `climbable` custom
  data is `true` (`WallClimbableProvider`). If a tileset lacks the layer, nothing is climbable.
  All three tilesets define it: `tilesets/Platform01.tres` (western forest, Hometown, `level_02`,
  part of `underground_01`), `tilesets/platform01/platform_01.tres` (eastern forest, fields) and
  `tilesets/underground1/underground1.tres`.
- Like Celeste, walls are climbable by default: in `Platform01.tres` every solid tile of the
  `Ground` and `Grass` terrains is climbable; bridges (one-way), spikes and non-terrain tiles
  are not. Use a non-climbable tile on purpose when a wall should not be climbable.
- **Carved stone blocks** (`Platform01.tres` source 0, atlas `(0,11)` and `(3,11)`) are the
  non-climbable surface: they look clearly different from grassy ground, so players can tell.
  The tile tool's `stone:` op paints them. Used in the western forest's left loop.
- **Masonry** (source 2, the brick rows 8 to 13, alternative tile 1) is solid, darkened and not
  climbable: piers and walls. The plain bricks (alternative 0) have no collision. The tile tool's
  map op paints masonry with `M`, using columns 7 to 10 only (the others have see-through corners).
- Decorations go on a `Decor` `TileMapLayer` and backdrops (fort walls) on a `Backdrop` layer, both
  with `collision_enabled = false`; the tile tool's map op paints them (see `game/tools/README.md`).
- The house fire's smoke looks like black squares when the node is scaled down; leave it at scale 1.
- **Crumbling planks** (`entities/crumbling_platform`, set `Width` in tiles, place at the top-left
  corner) shake when Hink lands on them, break, and come back after a while or when he respawns.
  Anything in group `reset_on_respawn` gets `ResetState()` on respawn and before each playtest
  search try.
- Jumping on the frame Hink walks off a ledge is a coyote jump (it used to be lost).
- Any jump or dash ends coyote time. Before, coyote time survived a double jump and gave a free
  ground jump (full refill) later in the fall: the bot found it as a mid-air "refill" with nothing near.
- Jump buffering: a jump pressed up to 0.1 s before landing (with no double jump left) fires on
  landing if jump is still held. A coyote wall jump pushes away from the last wall touched
  (`NormalForLastWallTouched` was never set, so it went straight up). Losing grip where grass meets
  stone gives wall coyote time.
- Stamina refills on every fresh grab (let go, grab again). A Celeste-style "only on the ground"
  stamina broke the broken bridge's cliff climb, so it was kept as is: limit climbing with stone or
  masonry, not with stamina.
- Hink is tinted blue in the air once the dash is used, and flashes red when his grip is about to go.
- The owner welcomes level design changes ("not holy", aim: Celeste-like). Propose and make them.
- When saving a resource from a running game (not the editor) with `ResourceSaver.save`, UIDs
  are dropped from the file header and `ext_resource` lines. Put them back before committing.
- Movement numbers for level design (`PlatformController`, gravity 600 from project settings):
  jump speed 150 gives about 19 px per jump, so jump plus double jump reaches about 37 px.
  Climbing is 40 px/s with a 2 s grab limit, so a single climb covers at most about 80 px.
  A wall that should require wall climb needs to be clearly over 37 px and well under 80 px.
- Horizontal reach (measured by the bot): jump + double jump carries about 83 px from standing
  and clears gaps up to about 100 px edge to edge; adding the dash, about 145 px. A gap that should
  need the dash is at least 13 tiles wide, better 15. A step that needs an upward dash: about 7 tiles.
- To build a new level from scratch, write an ASCII map and paint it with the tile tool's `map:` op
  (see `game/tools/README.md`), as `broken_bridge` does. Design notes for new levels go in `game/design/`.
- To change tiles from a script, instantiate the level without adding it to the tree, use
  `set_cells_terrain_connect` so edges autotile, and write the base64 of the layer's
  `tile_map_data` back into that single line of the `.tscn`. This keeps the diff small.
- Rooms are `Area2D`s under `Rooms` and drive the camera. Each room usually has a `Checkpoint`.
  Keep a room's checkpoint inside that room's area: one placed in the neighbouring room broke
  respawning there (the bot's jumps all failed after the first death).
- The playtest bot's `reach` search fails when the target is in another room, even for an easy hop
  (the broken bridge's piers 2 and 3). Script such a hop with `hold` lines instead.
- Before a `teleport` that follows a `reach`/`unreachable` search, put `wait 10` and
  `waituntil enabled`: a death in the search's last try (a bat's is deferred) can still start a
  respawn, whose tween then drags Hink back to the checkpoint.
- A route that ends on the world map needs `state WorldState.Overworld01State.HasEverVisited true`,
  or the first-visit cutscene keeps Hink disabled.
- Bouncing on a jumpy bat (`entities/jumpy-bat`) counts as a ground jump: full jump and the
  double jump refilled. The eastern forest's chest pocket is reached by a staircase of bats,
  not by climbing. Wall climb comes only from that chest (owner's decision).
  To bounce high, keep jump held through the bounce: pressing it fresh right after the bounce
  spends the double jump at once.
- Grabbing a climbable wall gives the dash back, and so does a wall jump. With masonry bands in a
  grass wall: climb to the band, let go, dash up (about 50 px) and grab the grass above.

## Challenge rooms

- `world/challenges/`: a Celeste-style chapter of 11 single-screen rooms, built from ASCII maps by
  `tools/challenge_rooms/build.py`. See `world/challenges/README.md` (playing, room format, rebuilding).
  Run the scene directly (F6); Tab / Shift+Tab skip rooms.
- New mechanics in `entities/challenge/` (dash crystal, red/blue flip blocks that swap on every dash,
  touch switches and a gate, zip movers, falling blocks, starry blocks you dash through, berries,
  goal flag) are drawn in code, no art.
- Owner feedback on the first version: rooms were "start left, one challenge, go right" and 90% empty.
  From room 4 on, every room has several steps, uses the whole screen and varies its entry and exit
  sides. Keep new rooms that way.
- Room routes start with `origin Rooms/RoomNN` and use `@col,row` cells, so they survive earlier rooms
  moving. Rooms 1 to 3 still use absolute positions.
- Spikes kill through a 6x6 box in the tile's middle, so spikes level with the floor beside them kill on
  takeoff; put them a row lower. One-tile passages snag Hink (exactly his width): use two.
- Owner feedback: rooms were too hard only because of tiny margins over spikes. Make the maneuver the
  challenge, not the pixel margin: at least five rows of air in a dash corridor over spikes.
- Riding a zip mover doesn't show in Hink's velocity: time a jump off it in frames, not with `vy<`.
- A sideways dash carries about 50 px; vertical rises: jump 19, double jump 19, dash about 45.
- An `Area2D` near the player must be on collision layer 0 (mask 1 to see the player): the player's
  squish rays collide with areas, and two areas on both sides would kill him.
- Things the player changes on the way (flip blocks, switches) join group `search_state` with
  `SaveSearchState()` / `RestoreSearchState()`: the playtest search saves them when it starts and
  restores them before each try. `reset_on_respawn` alone would put them back to the level's start
  state before every try, so the bot would solve a different room.
- To prove a platform or object is needed, remove it from the room map, rebuild, run `unreachable`,
  and put it back.
- The search tries one dash direction per plan, so a room that needs dashes in different directions
  (crystal chains) is scripted with `hold` lines and `log` to tune. A dash takes about 9 frames to
  end: a dash pressed before that is ignored, so put `hold <dir> 6` or more between two dashes.

## Story chapters (the skeleton)

- `world/chapters/NN_name/`: chapters 3 to 9 as plain rooms, built by the same builder with a folder
  argument (`build.py world/chapters/03_old_fort --paint`). See `world/chapters/README.md`. The root
  script is `Chapter.cs` (story per room, emblem grants, wind, darkness, the exit to the map).
- Done chapters are in `GameState.ChaptersState`; map portals show once their `Requires` chapters are
  done. Routes set that up with `chapters id1 id2`; a chapter's own id skips its story.
- Import (`--headless --import`) after creating or editing a `.dialogue` file, before painting or
  playing: otherwise "No loader found" or the old text.
- An open room edge leaks into the neighbouring room: the gatehouse's open top-right let Hink skip its
  gate. Close room edges with a wall where a skip would matter.
- The boomerang sticks only in `W` wood (`WoodWall`, group `wood`) and makes a small one-way foothold;
  other walls bounce it back. Its foothold is about 11 px above where Hink's feet were when he threw:
  throw at the top of a jump, then double jump to get above the blade and land on it. Throwing again
  frees the stuck blade, so footholds can be chained up a wood wall. With the pull upgrade, throw
  again pulls Hink to the stuck blade instead (`PulledState`, gives the dash back), unless he is close
  and above it (on its foothold or jumping from it): then it throws anew, so chaining still works.
- The blade flies only about 40 px before it turns back: wood meant for a throw must be within about
  45 px of where Hink can throw from. Wait for it to stick (about 10 frames) before throwing again.
- Wind is `PlatformController.Wind` (px/s), set by the chapter per room; it doesn't push while Hink
  grabs a wall. The gust phase is in `search_state`, so the bot's search replays it. Hink runs at
  80 px/s: wind of 90 blew him backwards out of the room. Keep headwinds about 20 to 25, gusts about
  45 to 50, and pillars in gusty rooms about 6 tiles wide.
- In wind, the bot's `reach` failed onto a far ledge that a scripted jump made easily: script those.
- Fading blocks restart their clock on respawn, and the bot's search doesn't wait: a `reach` onto them
  fails if they fade mid-try. Put a `wait N` before it (try a few values in parallel; any that passes
  is deterministic).
- A `reach` from a high ledge to a far spot on the floor often fails: `hold right until x>N` to drop
  down first.
- Routes keep the `origin` room's offset after the scene changes: positions checked on the world map
  are relative to that room too (subtract its pixel position).
- To launch Godot from PowerShell with `Start-Process`, set `DOTNET_ROOT` and `PATH` in the same call,
  or it fails with "failed to load .NET runtime".

## World map

- Built from `game/world/overworld_01/world_map.txt` (ASCII, 16 px tiles) by `tools/world_map/build.py`
  into `world_map.tscn`; read `world/overworld_01/README.md`. Edit the map file and rebuild, never the
  generated scene. The old hand-drawn map (`overworld_stage.tscn` and the `overworld_01_alt*` scenes)
  is no longer used.
- **A compact path map** (owner's decision, 2026-12-06), like Super Mario World or Shovel Knight: Hink
  moves along roads from stop to stop (`PathMap`, `MapPath`, path mode in `OverworldController`).
  The owner found walking freely with a linear story confusing ("where now?"), and asked for a map
  as compact as those games', with room for secret roads and hidden levels. Don't go back to free
  walking or a big map.
- Owner's rule: **the world guides the player, it doesn't tell them where to go**. A road opens with
  the story and is drawn in front of the player the next time he is on the map (seen once, stored as
  `path:<node name>` in `ChaptersState.Seen`). What blocks a road belongs to the world (no bridge,
  felled trees, palisades). Places look like places (tileset icons), not level dots.
- The `stage` lines in the map's header are the story's order; the builder derives from them when
  each road and place opens, and fails if one is reached too early or never. Keep them up to date.
- Secret roads: a gate whose requirement is a secret id a level marks done (see the map's README).
- Walking out of a chapter's first room returns to its map portal (`entry_portal`, the `Entrance` area).
  Before, the open entry let Hink fall out of the fort forever.
- A place is a `BlockingPortal` on collision layer 8192 only (the player's portal detector), so Hink
  stands on it; its `SpawnPoint` is the cell's centre, the stop. Portals are in `WorldMap/Portals`
  (found by name through group `portals`). Routes use `spawn PortalName`, then `hold interact 2` to go
  in, and `expect at=PortalName`; to walk, `hold <dir> until ...` then `hold none` (Hink finishes the
  road on his own).
- A route that marks chapters done sees their roads drawn in when it reaches the map (a cutscene of a
  few seconds): wait with `waituntil enabled max 1500`.
- `GODOT=` for the Python builders must be the Godot `.exe` (Windows Python can't run a bash wrapper),
  with `DOTNET_ROOT` exported in the same shell.

## Portals and checkpoints

- Portals implement `IPortal`. `BlockingPortal` (used on the world map) is a place Hink stands on;
  its origin is where its label bubble shows, and the player spawns at its `SpawnPoint` child marker.
- Checkpoints are saved as their path within the level (`./Rooms/LeftRoom1/Checkpoint`),
  because most are simply named `Checkpoint`. A save holding a bare name (older saves) falls
  back to the first checkpoint with that name.

## Git

- The owner has asked for changes to be committed and pushed straight to `main`, in small,
  focused commits with descriptive messages.
