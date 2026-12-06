using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Godot;
using Theadventureofhink.autoloads;
using Theadventureofhink.entities.portals;
using Theadventureofhink.game_state;

namespace Theadventureofhink.tools.playtest;

/// <summary>
/// Plays a level with scripted input and checks where the player ends up: an automated playtest.
///
/// Run (headless, deterministic 60 fps):
///   Godot --headless --fixed-fps 60 --path game res://tools/playtest/playtest_runner.tscn -- route=res://tools/playtest/routes/x.route
/// Add out=DIR (and run with a window) to save screenshots from "shot" commands.
/// The process exits with code 0 when the route passes and 1 when it fails.
///
/// See tools/playtest/README.md for the route format.
/// </summary>
public partial class PlaytestRunner : Node2D
{
    public override void _Ready()
    {
        CultureInfo.DefaultThreadCurrentCulture = CultureInfo.InvariantCulture;
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        var args = ParseArgs();
        if (!args.TryGetValue("route", out var routePath))
        {
            GD.PrintErr("playtest: missing route=res://...");
            GetTree().Quit(2);
            return;
        }

        var bot = new PlaytestBot
        {
            Name = "PlaytestBot",
            RoutePath = routePath,
            OutDir = args.GetValueOrDefault("out", ""),
            Verbose = args.GetValueOrDefault("verbose", "0") == "1"
        };
        // Lives next to the autoloads, so it survives the scene change to the level.
        GetTree().Root.CallDeferred(Node.MethodName.AddChild, bot);
    }

    private static Dictionary<string, string> ParseArgs()
    {
        var d = new Dictionary<string, string>();
        foreach (var a in OS.GetCmdlineUserArgs())
        {
            var kv = a.Split('=', 2);
            d[kv[0]] = kv.Length > 1 ? kv[1] : "1";
        }

        return d;
    }
}

public partial class PlaytestBot : Node
{
    public string RoutePath;
    public string OutDir;
    public bool Verbose;

    private readonly List<string[]> _commands = new();
    private int _pc;
    private int _frame;
    private int _commandFrame;
    private int _deathsAtStart;
    private bool _allowDeath;
    private bool _started;
    private bool _finished;
    private int _failures;
    private string _level;
    private string _startPortal = "StartPortal";
    private string _spawn;

    /// <summary>The "origin" node path: coordinates in the route are relative to it (see ResolveOrigin).</summary>
    private string _originPath;

    private Vector2 _origin;
    private readonly HashSet<string> _held = new();
    private string _shotPending;

    private GameManager _gm;
    private GameStateManager _gsm;
    private features.player.Player Player => _gm.Player;

    public override void _Ready()
    {
        ProcessPhysicsPriority = -1000;
        ProcessPriority = -1000;
        _gm = GetNode<GameManager>(Singletons.GameManager);
        _gsm = GetNode<GameStateManager>(Singletons.GameStateManager);

        LoadRoute();

        Log($"route {RoutePath}: level {_level}");
        _gm.NewCheckpointName = null;
        _gm.IsEnteringNewScene = true;
        _gm.NewScenePortalName = _startPortal;
        _gm.LoadScene(_level);
    }

    private void LoadRoute()
    {
        var text = FileAccess.GetFileAsString(RoutePath);
        if (string.IsNullOrEmpty(text))
        {
            Fail($"cannot read route {RoutePath}");
            GetTree().Quit(2);
            return;
        }

        var skills = _gsm.GameState.PlayerState.PlayerSkillsState;
        foreach (var raw in text.Split('\n'))
        {
            var line = raw.Split('#')[0].Trim();
            if (line.Length == 0) continue;
            var p = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            switch (p[0])
            {
                case "level":
                    _level = p[1];
                    break;
                case "portal":
                    _startPortal = p[1];
                    break;
                case "skills":
                    foreach (var s in p.Skip(1))
                    {
                        switch (s)
                        {
                            case "double_jump": skills.CanDoubleJump.SetValue(true); break;
                            case "wall_jump": skills.CanWallJump.SetValue(true); break;
                            case "climb": skills.CanClimbWalls.SetValue(true); break;
                            case "dash": skills.CanDash.SetValue(true); break;
                            case "boomerang": skills.CanThrowBoomerang.SetValue(true); break;
                            case "boomerang_pull": skills.CanBoomerangPull.SetValue(true); break;
                            case "all":
                                skills.CanDoubleJump.SetValue(true);
                                skills.CanWallJump.SetValue(true);
                                skills.CanClimbWalls.SetValue(true);
                                skills.CanDash.SetValue(true);
                                break;
                            default: Fail("unknown skill " + s); break;
                        }
                    }

                    break;
                case "chapters":
                    // chapters old_fort interlude: these chapters count as done (ChaptersState).
                    foreach (var id in p.Skip(1))
                    {
                        _gsm.GameState.ChaptersState.Complete(id);
                    }

                    break;
                case "state":
                    // state Path.To.BooleanState true, e.g. state WorldState.HometownState.WellIsOpen true
                    SetBooleanState(p[1], p.Length < 3 || p[2] == "true");
                    break;
                case "spawn":
                    _spawn = p[1];
                    break;
                case "origin":
                    _originPath = p[1];
                    break;
                case "allow_death":
                    _allowDeath = true;
                    break;
                default:
                    _commands.Add(p);
                    break;
            }
        }
    }

    private void SetBooleanState(string path, bool value)
    {
        var b = GetBooleanState(path);
        if (b != null) b.SetValue(value);
    }

    private BooleanState GetBooleanState(string path)
    {
        object o = _gsm.GameState;
        foreach (var part in path.Split('.'))
        {
            var t = o.GetType();
            o = (object)t.GetField(part)?.GetValue(o) ?? t.GetProperty(part)?.GetValue(o);
            if (o == null)
            {
                Fail("unknown state " + path);
                return null;
            }
        }

        if (o is BooleanState b) return b;
        Fail(path + " is not a BooleanState");
        return null;
    }

    public override void _PhysicsProcess(double delta)
    {
        // Godot may run callbacks with the OS culture (decimal commas); keep logs and parsing invariant.
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        if (_finished) return;
        _frame++;

        if (!_started)
        {
            // Wait for the GameManager to place and enable the player, or for a cutscene the level
            // starts on entry (the route then begins with a dialogue command).
            var inScene = GetTree().CurrentScene != null && GetTree().CurrentScene.SceneFilePath == _level;
            var balloon = FindBalloon(GetTree().Root);
            if (inScene && (Player.Enabled || (balloon != null && balloon.Visible)))
            {
                _started = true;
                Spawn();
                _deathsAtStart = _gsm.GameState.PlayerState.PlayerStatsState.NumberOfDeaths;
                Log($"start at {Pos()} (frame {_frame})");
                _commandFrame = 0;
            }
            else if (_frame > 60 * 20)
            {
                Fail("player was never enabled");
                Finish();
            }

            return;
        }

        if (!_allowDeath && _reach == null && _gsm.GameState.PlayerState.PlayerStatsState.NumberOfDeaths > _deathsAtStart)
        {
            Fail($"player died near {Pos()} during: {string.Join(' ', _commands[Math.Max(0, _pc - 1)])}");
            Finish();
            return;
        }

        RunCommands();
    }

    public override void _Process(double delta)
    {
        if (_shotPending != null)
        {
            SaveShot(_shotPending);
            _shotPending = null;
        }
    }

    private void Spawn()
    {
        ResolveOrigin();
        if (string.IsNullOrEmpty(_spawn)) return;

        Vector2 pos;
        var scene = GetTree().CurrentScene;
        if (_spawn.Contains(','))
        {
            pos = Point(_spawn);
        }
        else
        {
            // A node path, or a portal's name wherever it is in the scene (the world map's portals are
            // in WorldMap/Portals). A portal puts Hink where it would: at its spawn point.
            var node = scene.GetNodeOrNull<Node2D>(_spawn) ?? GetTree().GetNodesInGroup("portals")
                .OfType<Node2D>().FirstOrDefault(n => n.Name == _spawn);
            if (node == null)
            {
                Fail("spawn node not found: " + _spawn);
                return;
            }

            pos = node is BlockingPortal portal ? portal.GetSpawnPosition() : node.GlobalPosition;
            if (node is Checkpoint cp) _gm.CurrentCheckpoint = cp;
        }

        Player.GlobalPosition = pos;
        Player.Velocity = Vector2.Zero;
        _gm.LastSpawnPoint = pos;
    }

    private bool _heldThisFrame;

    /// <summary>
    /// Runs commands until one needs a later frame. A command that holds input always uses up the
    /// frame, so the player sees that input before the next command runs.
    /// </summary>
    private void RunCommands()
    {
        _heldThisFrame = false;
        while (_pc < _commands.Count)
        {
            var c = _commands[_pc];
            var done = Step(c);
            if (done)
            {
                if (Verbose) Log($"  done '{string.Join(' ', c)}' at {Pos()} state={StateName()}");
                _pc++;
                _commandFrame = 0;
                if (!_heldThisFrame) continue;
                return;
            }

            _commandFrame++;
            if (!_heldThisFrame) ReleaseAll();
            return;
        }

        Log(_failures == 0 ? "PASS" : $"FAIL ({_failures} failed checks)");
        Finish();
    }

    /// <summary>Executes one frame of a command. Returns true when the command is complete.</summary>
    private bool Step(string[] c)
    {
        switch (c[0])
        {
            case "wait":
                return _commandFrame >= Frames(c[1]);

            case "hold":
            {
                // hold left+jump 20 | hold left until x<-100 [max 300]
                Hold(c[1]);
                var untilIdx = Array.IndexOf(c, "until");
                if (untilIdx < 0) return _commandFrame + 1 >= Frames(c[2]);
                var max = MaxFrames(c);
                var conds = c.Skip(untilIdx + 1).TakeWhile(x => x != "max").ToArray();
                if (Check(conds)) return true;
                if (_commandFrame >= max)
                {
                    Fail($"timeout after {max} frames: {string.Join(' ', c)} (at {Pos()}, state {StateName()})");
                    return true;
                }

                return false;
            }

            case "tap":
                // tap jump: press for one frame
                Hold(c[1]);
                return true;

            case "waituntil":
            {
                var max = MaxFrames(c);
                var conds = c.Skip(1).TakeWhile(x => x != "max").ToArray();
                if (Check(conds)) return true;
                if (_commandFrame >= max)
                {
                    Fail($"timeout after {max} frames: {string.Join(' ', c)} (at {Pos()}, state {StateName()})");
                    return true;
                }

                return false;
            }

            case "expect":
                if (!Check(c.Skip(1).ToArray()))
                {
                    Fail($"expect {string.Join(' ', c.Skip(1))} failed at {Pos()} state={StateName()}");
                }
                else
                {
                    Log($"ok: {string.Join(' ', c)}  ({Pos()})");
                }

                return true;

            case "dialogue":
                // Clicks through dialogue until none has been showing for a while.
                return StepDialogue(c);

            case "reach":
            case "unreachable":
            {
                // reach x,y [r=6] [nograb] [dash]: search for a maneuver that lands there (see ReachSearch).
                // unreachable x,y ...: passes only when the whole search fails.
                if (_commandFrame == 0)
                {
                    var opts = c.Skip(2).ToArray();
                    var r = opts.FirstOrDefault(o => o.StartsWith("r="));
                    _reach = new ReachSearch(this, Point(c[1]), r != null ? F(r[2..]) : 6f,
                        allowGrab: !opts.Contains("nograb"),
                        allowDash: opts.Contains("dash"));
                }

                var result = _reach.Step();
                if (result == ReachSearch.Result.Running) return false;
                var found = result == ReachSearch.Result.Found;
                var from = Pos(_reach.Start);
                if (c[0] == "reach")
                {
                    if (found) Log($"reached {c[1]}: {_reach.Describe()} ({_reach.Tries} tries)");
                    else Fail($"cannot reach {c[1]} from {from} ({_reach.Tries} tries)");
                }
                else
                {
                    if (found) Fail($"{c[1]} should be unreachable but: {_reach.Describe()} from {from}");
                    else Log($"ok: {c[1]} unreachable from {from} ({_reach.Tries} tries)");
                }

                _reach = null;
                // Deaths while searching are expected; only count deaths after this point.
                _deathsAtStart = Deaths;
                return true;
            }

            case "teleport":
            {
                Player.GlobalPosition = Point(c[1]);
                Player.Velocity = Vector2.Zero;
                return true;
            }

            case "log":
                Log($"log {string.Join(' ', c.Skip(1))}: {Pos()} vel={Player.Velocity} state={StateName()} " +
                    $"floor={Player.IsOnFloor()} wall={Player.IsOnWall()}");
                return true;

            case "shot":
                _shotPending = c[1];
                return true;

            case "trace":
                // trace N: log position every frame for N frames
                if (_commandFrame % 2 == 0)
                    Log($"  trace f{_commandFrame}: {Pos()} vel={Player.Velocity.X:0},{Player.Velocity.Y:0} {StateName()}");
                return _commandFrame + 1 >= Frames(c[1]);

            default:
                Fail("unknown command " + c[0]);
                return true;
        }
    }

    private int _dialogueIdleFrames;
    private ReachSearch _reach;

    // Used by ReachSearch.
    internal features.player.Player PlayerNode => Player;
    internal int Deaths => _gsm.GameState.PlayerState.PlayerStatsState.NumberOfDeaths;
    internal void HoldInput(string spec) => Hold(spec);
    internal string CurrentState => StateName();
    internal void Trace(string msg)
    {
        if (Verbose) Log(msg);
    }

    private bool StepDialogue(string[] c)
    {
        var max = MaxFrames(c, 60 * 120);
        var balloon = FindBalloon(GetTree().Root);
        if (balloon != null && balloon.Visible)
        {
            _dialogueIdleFrames = 0;
            RecordLine(balloon);
            if (_commandFrame % 6 == 0)
            {
                var click = new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = true };
                balloon.EmitSignal(Control.SignalName.GuiInput, click);
            }
        }
        else
        {
            _dialogueIdleFrames++;
        }

        if (_commandFrame >= max)
        {
            Fail("dialogue did not finish");
            return true;
        }

        // Done when no dialogue showed for 1.5 s and the player can move again.
        return _dialogueIdleFrames > 90 && Player.Enabled;
    }

    private readonly List<string> _said = new();

    /// <summary>Remembers each dialogue line shown ("Character: text"), for said= checks.</summary>
    private void RecordLine(Control balloon)
    {
        var character = balloon.GetNodeOrNull<RichTextLabel>("%CharacterLabel")?.GetParsedText() ?? "";
        var text = balloon.GetNodeOrNull<RichTextLabel>("%DialogueLabel")?.GetParsedText() ?? "";
        if (text.Length == 0) return;
        var line = $"{character}: {text}";
        // While text is typing, the same line grows; keep only the longest version.
        if (_said.Count > 0 && line.StartsWith(_said[^1], StringComparison.Ordinal)) _said[^1] = line;
        else if (_said.Count == 0 || !_said[^1].StartsWith(line, StringComparison.Ordinal))
        {
            _said.Add(line);
            if (Verbose) Log($"  says {line}");
        }
    }

    private static Control FindBalloon(Node n)
    {
        foreach (var child in n.GetChildren())
        {
            if (child is Control ctl && ctl.Name == "Balloon" && ctl.IsVisibleInTree()) return ctl;
            var found = FindBalloon(child);
            if (found != null) return found;
        }

        return null;
    }

    private bool Check(string[] conds)
    {
        foreach (var cond in conds)
        {
            if (!CheckOne(cond)) return false;
        }

        return true;
    }

    private bool CheckOne(string cond)
    {
        // !cond: the condition does not hold.
        if (cond.StartsWith('!')) return !CheckOne(cond[1..]);

        var pos = Player.GlobalPosition;
        if (cond == "floor") return Player.IsOnFloor();
        if (cond == "wall") return Player.IsOnWall();
        if (cond == "enabled") return Player.Enabled;
        if (cond == "alive") return _gsm.GameState.PlayerState.PlayerStatsState.NumberOfDeaths == _deathsAtStart;
        if (cond.StartsWith("state=")) return StateName() == cond[6..];
        if (cond.StartsWith("scene=")) return GetTree().CurrentScene?.SceneFilePath == cond[6..];
        if (cond.StartsWith("skill="))
        {
            var s = _gsm.GameState.PlayerState.PlayerSkillsState;
            return cond[6..] switch
            {
                "dash" => s.CanDash.Value,
                "double_jump" => s.CanDoubleJump.Value,
                "wall_jump" => s.CanWallJump.Value,
                "climb" => s.CanClimbWalls.Value,
                "boomerang" => s.CanThrowBoomerang.Value,
                "boomerang_pull" => s.CanBoomerangPull.Value,
                _ => false
            };
        }

        if (cond.StartsWith("checkpoint="))
        {
            var cp = _gm.CurrentCheckpoint;
            return cp != null && GetTree().CurrentScene.GetPathTo(cp).ToString() == cond[11..].TrimStart('.', '/');
        }

        if (cond.StartsWith("said="))
        {
            // said=Some_words: a dialogue line containing the words (underscores are spaces) was shown.
            var words = cond[5..].Replace('_', ' ');
            return _said.Any(l => l.Contains(words, StringComparison.OrdinalIgnoreCase));
        }

        if (cond.StartsWith("music="))
        {
            // music=VillageAttack: the music manager plays (or is about to play) this track.
            var current = GetNode<MusicManager>(Singletons.MusicManager).CurrentTrack;
            return (current?.ToString() ?? "none") == cond[6..];
        }

        if (cond.StartsWith("flag="))
        {
            // flag=WorldState.HometownState.WellIsOpen: a BooleanState in the game state is true.
            return GetBooleanState(cond[5..])?.Value == true;
        }

        if (cond.StartsWith("gone="))
        {
            // gone=Path: the node no longer exists (collected, exploded, ...)
            var n = GetTree().CurrentScene.GetNodeOrNull(cond[5..]);
            return n == null || n.IsQueuedForDeletion();
        }

        if (cond.StartsWith("visible="))
        {
            // visible=Path: the node exists and is visible (in the current scene).
            var n = GetTree().CurrentScene.GetNodeOrNull<CanvasItem>(cond[8..]);
            return n != null && n.IsVisibleInTree();
        }

        if (cond.StartsWith("at="))
        {
            // at=PortalName: Hink stands where that portal puts him (within 12 px), whatever the origin.
            var portal = GetTree().GetNodesInGroup("portals").OfType<IPortal>()
                .FirstOrDefault(p => p.GetName() == cond[3..]);
            return portal != null && pos.DistanceTo(portal.GetSpawnPosition()) <= 12;
        }

        if (cond.StartsWith("near="))
        {
            // near=x,y,r
            var p = cond[5..];
            var comma = p.LastIndexOf(',');
            return pos.DistanceTo(Point(p[..comma])) <= F(p[(comma + 1)..]);
        }

        foreach (var op in new[] { "<=", ">=", "<", ">" })
        {
            var i = cond.IndexOf(op, StringComparison.Ordinal);
            if (i <= 0) continue;
            var axis = cond[..i];
            var v = F(cond[(i + op.Length)..]);
            var a = axis switch
            {
                "x" => pos.X - _origin.X,
                "y" => pos.Y - _origin.Y,
                "vx" => Player.Velocity.X,
                "vy" => Player.Velocity.Y,
                _ => float.NaN
            };
            if (float.IsNaN(a)) break;
            return op switch
            {
                "<" => a < v,
                ">" => a > v,
                "<=" => a <= v,
                _ => a >= v
            };
        }

        Fail("unknown condition " + cond);
        return true;
    }

    private void Hold(string spec)
    {
        _heldThisFrame = true;
        var wanted = new HashSet<string>();
        if (spec != "none")
        {
            foreach (var a in spec.Split('+'))
            {
                wanted.Add(a switch
                {
                    "left" => "move_left",
                    "right" => "move_right",
                    "up" => "move_up",
                    "down" => "move_down",
                    "grab" => "grab_wall",
                    _ => a
                });
            }
        }

        foreach (var a in _held.Where(a => !wanted.Contains(a)).ToList())
        {
            Input.ActionRelease(a);
            _held.Remove(a);
        }

        foreach (var a in wanted.Where(a => !_held.Contains(a)))
        {
            Input.ActionPress(a);
            _held.Add(a);
        }
    }

    private void ReleaseAll()
    {
        foreach (var a in _held) Input.ActionRelease(a);
        _held.Clear();
    }

    private void SaveShot(string name)
    {
        if (string.IsNullOrEmpty(OutDir) || DisplayServer.GetName() == "headless") return;
        var img = GetViewport().GetTexture().GetImage();
        var path = $"{OutDir}/{name}.png";
        img.SavePng(path);
        Log("shot " + path);
    }

    private string StateName() => Player.PlatformController?.CurrentStateName ?? "?";

    private string Pos() => Pos(Player.GlobalPosition);

    /// <summary>A position as the route writes it: relative to the origin, if the route has one.</summary>
    private string Pos(Vector2 global)
    {
        var p = global - _origin;
        return FormattableString.Invariant($"({p.X:0.0}, {p.Y:0.0})");
    }

    /// <summary>
    /// A point in the route: "x,y" in pixels, or "@col,row" for the centre of a tile cell (where Hink
    /// stands when that cell is just above the floor). Both are relative to the origin, if any.
    /// </summary>
    private Vector2 Point(string s)
    {
        var cell = s.StartsWith('@');
        var xy = (cell ? s[1..] : s).Split(',');
        var v = new Vector2(F(xy[0]), F(xy[1]));
        return _origin + (cell ? v * 8 + new Vector2(4, 4) : v);
    }

    /// <summary>
    /// "origin Rooms/Room04": route coordinates count from the top-left corner of that node's rectangle
    /// collision shape (a room), or from the node's position. Keeps a room's route valid when the
    /// rooms before it move.
    /// </summary>
    private void ResolveOrigin()
    {
        if (string.IsNullOrEmpty(_originPath)) return;
        var node = GetTree().CurrentScene.GetNodeOrNull<Node2D>(_originPath);
        if (node == null)
        {
            Fail("origin node not found: " + _originPath);
            return;
        }

        var shape = node.GetChildren().OfType<CollisionShape2D>().FirstOrDefault();
        _origin = shape?.Shape is RectangleShape2D rect
            ? shape.GlobalPosition - rect.Size / 2
            : node.GlobalPosition;
    }

    private static int Frames(string s) =>
        s.EndsWith('s') ? (int)Math.Round(F(s[..^1]) * 60) : int.Parse(s, CultureInfo.InvariantCulture);

    private static int MaxFrames(string[] c, int def = 600)
    {
        var i = Array.IndexOf(c, "max");
        return i >= 0 && i + 1 < c.Length ? Frames(c[i + 1]) : def;
    }

    private static float F(string s) => float.Parse(s, CultureInfo.InvariantCulture);

    private void Fail(string msg)
    {
        _failures++;
        GD.Print($"[playtest] FAIL: {msg}");
    }

    private static void Log(string msg) => GD.Print("[playtest] " + msg);

    private void Finish()
    {
        _finished = true;
        ReleaseAll();
        var code = _failures == 0 ? 0 : 1;
        GD.Print($"[playtest] RESULT {(code == 0 ? "PASS" : "FAIL")} {RoutePath}");
        GetTree().CreateTimer(0.2).Timeout += () => GetTree().Quit(code);
    }
}
