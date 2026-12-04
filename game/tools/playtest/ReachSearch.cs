using System;
using System.Collections.Generic;
using Godot;

namespace Theadventureofhink.tools.playtest;

/// <summary>
/// Finds a maneuver that takes the player from where they stand to a target spot, by trying candidates
/// in the real game: run toward the target, jump when within some distance, hold jump for a while,
/// maybe double jump, maybe delay steering, maybe grab and climb a wall, maybe dash.
/// Each candidate starts from the same state (the player is teleported back and set idle), so the
/// first one that lands on the target is a real, repeatable way to get there.
/// </summary>
public class ReachSearch
{
    public enum Result
    {
        Running,
        Found,
        NotFound
    }

    private record Plan(int D, int J1, int Dj, int HDelay, bool Grab, int DashAt, string DashDir);

    private enum Phase
    {
        Settle,
        Reset,
        Run,
        DeathWait
    }

    private const int MaxPlanFrames = 360;

    /// <summary>Nodes with SaveSearchState() and RestoreSearchState(), called at the start of a search and before each try.</summary>
    public const string SearchStateGroup = "search_state";

    private readonly PlaytestBot _bot;
    private readonly Vector2 _target;
    private readonly float _radius;
    private readonly List<Plan> _plans = new();

    private Phase _phase = Phase.Settle;
    private int _phaseFrames;
    private int _planIndex = -1;
    private int _f;
    private int _airStart = -1;
    private int _lastJumpsLeft;
    private float _minY;
    private int _lastDashesLeft;
    private bool _jumped;
    private int _onTargetFrames;
    private int _deathsBefore;
    private float _lastX;
    private int _stuckFrames;

    public Vector2 Start { get; private set; }
    public int Tries => _planIndex + 1;

    public ReachSearch(PlaytestBot bot, Vector2 target, float radius, bool allowGrab, bool allowDash)
    {
        _bot = bot;
        _target = target;
        _radius = radius;

        var dashes = new List<(int, string)> { (-1, "") };
        if (allowDash)
        {
            foreach (var at in new[] { 1, 6, 12, 18 })
            foreach (var dir in new[] { "h", "uh", "u" })
                dashes.Add((at, dir));

            // Late dashes, after a late double jump: the longest jumps.
            foreach (var at in new[] { 30, 40, 50 })
            foreach (var dir in new[] { "h", "uh", "u" })
                dashes.Add((at, dir));
        }

        foreach (var grab in allowGrab ? new[] { false, true } : new[] { false })
        foreach (var (dashAt, dashDir) in dashes)
        foreach (var dj in new[] { -1, 2, 6, 12, 20 })
        foreach (var j1 in new[] { 0, 16, 10, 5 })
        foreach (var d in new[] { 999, 0, 12, 24, 36, 48, 64, 80, 100 })
        foreach (var hdelay in new[] { 0, 12 })
        {
            // Without a ground jump, the player just walks toward the target (and maybe off a ledge).
            if (j1 == 0 && (d != 999 || hdelay != 0)) continue;
            _plans.Add(new Plan(d, j1, dj, hdelay, grab, dashAt, dashDir));
        }
    }

    public string Describe()
    {
        var p = _plans[_planIndex];
        var s = p.J1 == 0 ? "walk/drop" : $"jump within {p.D}px, hold {p.J1}f";
        if (p.Dj >= 0) s += $", double jump +{p.Dj}f";
        if (p.HDelay > 0) s += $", steer after {p.HDelay}f";
        if (p.Grab) s += ", grab/climb";
        if (p.DashAt >= 0) s += $", dash {p.DashDir} at {p.DashAt}f";
        return s;
    }

    public Result Step()
    {
        return StepInner();
    }

    private Result StepInner()
    {
        var player = _bot.PlayerNode;
        _phaseFrames++;
        switch (_phase)
        {
            case Phase.Settle:
                _bot.HoldInput("none");
                if (player.IsOnFloor() && player.Enabled && _phaseFrames > 3)
                {
                    Start = player.GlobalPosition;
                    // Things whose state the player changes on the way (flip blocks, switches) are
                    // put back to how they are now before every try, not to the level's start state.
                    player.GetTree().CallGroup(SearchStateGroup, "SaveSearchState");
                    return NextPlan();
                }

                if (_phaseFrames > 180) return Result.NotFound;
                return Result.Running;

            case Phase.DeathWait:
                _bot.HoldInput("none");
                // Skip the death teleport animation.
                foreach (var t in player.GetTree().GetProcessedTweens()) t.CustomStep(10);
                if (player.Enabled && _phaseFrames > 10) return _planIndex >= _plans.Count ? GiveUp() : Reset();
                return Result.Running;

            case Phase.Reset:
                _bot.HoldInput("none");
                if (_phaseFrames >= 3)
                {
                    _phase = Phase.Run;
                    _phaseFrames = 0;
                    _f = 0;
                    _airStart = -1;
                    _jumped = false;
                    _onTargetFrames = 0;
                    _deathsBefore = _bot.Deaths;
                    _lastX = player.GlobalPosition.X;
                    _stuckFrames = 0;
                }

                return Result.Running;

            default:
                return RunPlan();
        }
    }

    private Result NextPlan()
    {
        if (_planIndex >= 0 && _planIndex < _plans.Count)
            _bot.Trace($"  try {Describe()}: ended at {_bot.PlayerNode.GlobalPosition} after {_f}f, top y {_minY:0.#}");
        _planIndex++;
        if (_planIndex >= _plans.Count) return GiveUp();
        return Reset();
    }

    /// <summary>
    /// Out of plans: leave the player where the search started, not wherever the last try ended
    /// (maybe dead, or respawned at a checkpoint), so the route continues from the same spot.
    /// </summary>
    private Result GiveUp()
    {
        var player = _bot.PlayerNode;
        foreach (var t in player.GetTree().GetProcessedTweens()) t.CustomStep(10);
        player.GlobalPosition = Start;
        player.Velocity = Vector2.Zero;
        player.PlatformController.Enable();
        // Crumbled platforms come back, so every try sees the level as it was.
        player.GetTree().CallGroup("reset_on_respawn", "ResetState");
        player.GetTree().CallGroup(SearchStateGroup, "RestoreSearchState");
        return Result.NotFound;
    }

    private Result Reset()
    {
        var player = _bot.PlayerNode;
        player.GlobalPosition = Start;
        player.Velocity = Vector2.Zero;
        player.PlatformController.Enable();
        // Crumbled platforms come back, so every try sees the level as it was.
        player.GetTree().CallGroup("reset_on_respawn", "ResetState");
        player.GetTree().CallGroup(SearchStateGroup, "RestoreSearchState");
        _phase = Phase.Reset;
        _phaseFrames = 0;
        return Result.Running;
    }

    private Result RunPlan()
    {
        var player = _bot.PlayerNode;
        var p = _plans[_planIndex];
        var pos = player.GlobalPosition;

        if (_bot.Deaths > _deathsBefore)
        {
            _phase = Phase.DeathWait;
            _phaseFrames = 0;
            return NextPlanAfterDeath();
        }

        _minY = _f == 0 ? pos.Y : Mathf.Min(_minY, pos.Y);
        var onFloor = player.IsOnFloor();
        if (onFloor && Mathf.Abs(pos.X - _target.X) <= _radius && Mathf.Abs(pos.Y - _target.Y) <= _radius)
        {
            _onTargetFrames++;
            if (_onTargetFrames >= 3)
            {
                _bot.HoldInput("none");
                return Result.Found;
            }
        }
        else
        {
            _onTargetFrames = 0;
        }

        _stuckFrames = Mathf.Abs(pos.X - _lastX) < 0.01f && onFloor ? _stuckFrames + 1 : 0;
        _lastX = pos.X;
        if (_f > MaxPlanFrames || _stuckFrames > 30 || pos.Y > Mathf.Max(Start.Y, _target.Y) + 80)
        {
            return NextPlan();
        }

        // A bat bounce, a jump pad or a coyote jump (walking off a ledge, then jumping) refills the
        // double jump and dash in mid-air. Treat it like a fresh ground jump: run the plan's jump,
        // double jump and dash again from here, so one plan can cross a chain of bats.
        var controller = player.PlatformController;
        if (_airStart >= 0 && !onFloor && _f > _airStart + 2 && _bot.CurrentState != "GrabbingWall" &&
            (controller.JumpsLeft > _lastJumpsLeft || controller.DashesLeft > _lastDashesLeft))
        {
            _bot.Trace($"    refill at {_f}f, {pos}, state {_bot.CurrentState}: jumps {_lastJumpsLeft}->{controller.JumpsLeft}, dashes {_lastDashesLeft}->{controller.DashesLeft}");
            _airStart = _f;
            _jumped = true;
        }

        _lastJumpsLeft = controller.JumpsLeft;
        _lastDashesLeft = controller.DashesLeft;

        var dx = _target.X - pos.X;
        var dir = Mathf.Abs(dx) > 1.0f ? (dx > 0 ? "right" : "left") : "";
        var keys = new List<string>();

        if (_bot.CurrentState == "GrabbingWall")
        {
            keys.Add("up");
            keys.Add("grab");
        }
        else if (_airStart < 0)
        {
            if (!onFloor && _f > 0)
            {
                _airStart = _f; // Walked off a ledge.
            }
            else if (!_jumped && p.J1 > 0 && Mathf.Abs(dx) <= p.D)
            {
                _jumped = true;
                _airStart = _f;
                keys.Add("jump");
                if (p.HDelay == 0 && dir != "") keys.Add(dir);
            }
            else if (dir != "")
            {
                keys.Add(dir);
            }
        }

        if (_airStart >= 0 && _bot.CurrentState != "GrabbingWall" && !(_f == _airStart && _jumped))
        {
            var k = _f - _airStart;
            if (_jumped && k < p.J1) keys.Add("jump");
            var djAt = (_jumped ? p.J1 : 0) + p.Dj;
            if (p.Dj >= 0 && k >= djAt && k < djAt + 14) keys.Add("jump");
            if (k >= p.HDelay && dir != "") keys.Add(dir);
            if (p.Grab) keys.Add("grab");
            // Press dash once and hold its direction for a few frames, as a player would. With the
            // direction held for only the press frame, the bot's up-dashes came out sideways.
            if (p.DashAt >= 0 && k >= p.DashAt && k < p.DashAt + 3)
            {
                if (k == p.DashAt) keys.Add("dash");
                if (p.DashDir.Contains('u')) keys.Add("up");
                if (!p.DashDir.Contains('h')) keys.Remove(dir);
            }

            if (onFloor && k > 2)
            {
                // Landed: keep walking toward the target, but no second jump.
                keys.Clear();
                if (dir != "") keys.Add(dir);
            }
        }

        _bot.HoldInput(keys.Count == 0 ? "none" : string.Join('+', keys));
        _f++;
        return Result.Running;
    }

    private Result NextPlanAfterDeath()
    {
        _planIndex++;
        // Reset (or give up, when out of plans) once the death teleport is done (Phase.DeathWait).
        return Result.Running;
    }
}
