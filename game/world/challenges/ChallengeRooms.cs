using System.Collections.Generic;
using System.Linq;
using Godot;
using Theadventureofhink.autoloads;
using Theadventureofhink.entities.challenge;
using Theadventureofhink.game_state;

namespace Theadventureofhink.world.challenges;

/// <summary>
/// A chapter of single-screen challenge rooms, Celeste style: each room is one small movement problem,
/// and leaving it is the goal. Run this scene directly (F6 in the editor) to play from the first room.
/// Tab skips to the next room, Shift+Tab goes back one. At the goal it shows the time and deaths.
/// The rooms are built from ASCII maps: see game/world/challenges/README.md.
/// </summary>
public partial class ChallengeRooms : Node2D
{
    /// <summary>Shown when entering a room, in the order of the nodes under Rooms.</summary>
    [Export] public string[] RoomTitles = [];

    /// <summary>Rooms (0-based) played without the dash: the chapter hands it over after them.</summary>
    [Export] public int[] NoDashRooms = [];

    private GameManager _gameManager;
    private GameStateManager _gameStateManager;
    private CameraManager _cameraManager;

    private readonly List<Node2D> _rooms = new();
    private readonly Dictionary<int, int> _deathsPerRoom = new();
    private Node _lastCheckpoint;
    private int _currentRoom = -1;
    private int _lastDeaths;
    private double _time;
    private bool _running = true;

    private CanvasLayer _hud;
    private Label _title;
    private float _titleTime;
    private Label _timer;

    private PlayerStatsState Stats => _gameStateManager.GameState.PlayerState.PlayerStatsState;

    public override void _Ready()
    {
        _gameManager = GetNode<GameManager>(Singletons.GameManager);
        _gameStateManager = GetNode<GameStateManager>(Singletons.GameStateManager);
        _cameraManager = GetNode<CameraManager>(Singletons.CameraManager);

        // Every movement skill, so the rooms can be played without the story. The dash depends on the room.
        var skills = _gameStateManager.GameState.PlayerState.PlayerSkillsState;
        skills.CanDoubleJump.SetValue(true);
        skills.CanWallJump.SetValue(true);
        skills.CanClimbWalls.SetValue(true);
        skills.CanDash.SetValue(!NoDashRooms.Contains(0));

        _rooms.AddRange(GetNode("Rooms").GetChildren().OfType<Node2D>());
        _lastDeaths = Stats.NumberOfDeaths;

        GetNode<MusicManager>(Singletons.MusicManager).PlayTrack(Tracks.Track.HinkTheGame);
        BuildHud();
    }

    public override void _Process(double delta)
    {
        var player = _gameManager.Player;
        if (_running && player.Enabled)
        {
            _time += delta;
        }

        _timer.Text = FormatTime(_time);
        var berryNodes = GetTree().GetNodesInGroup("berries");
        if (berryNodes.Count > 0)
        {
            var got = berryNodes.OfType<Berry>().Count(b => b.Collected || b.Held);
            _timer.Text += $"\n{got}/{berryNodes.Count} *";
        }

        if (_titleTime > 0)
        {
            _titleTime -= (float)delta;
            _title.Modulate = new Color(1, 1, 1, Mathf.Clamp(_titleTime, 0, 1));
        }

        // Deaths so far count toward the room the player is in.
        var deaths = Stats.NumberOfDeaths;
        if (deaths != _lastDeaths && _currentRoom >= 0)
        {
            _deathsPerRoom[_currentRoom] = _deathsPerRoom.GetValueOrDefault(_currentRoom) + deaths - _lastDeaths;
        }

        _lastDeaths = deaths;

        var checkpoint = _gameManager.CurrentCheckpoint;
        if (checkpoint != null && checkpoint != _lastCheckpoint)
        {
            _lastCheckpoint = checkpoint;
            var room = _rooms.IndexOf(checkpoint.GetParent() as Node2D);
            if (room >= 0 && room != _currentRoom)
            {
                EnterRoom(room);
            }
        }
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (@event is InputEventKey { Pressed: true, Echo: false, Keycode: Key.Tab } key)
        {
            var next = Mathf.Clamp((_currentRoom < 0 ? 0 : _currentRoom) + (key.ShiftPressed ? -1 : 1), 0,
                _rooms.Count - 1);
            SkipToRoom(next);
            GetViewport().SetInputAsHandled();
        }
    }

    private void EnterRoom(int room)
    {
        _currentRoom = room;
        // Berries carried out of the last room are kept.
        GetTree().CallGroup("berries", "Keep");
        _gameStateManager.GameState.PlayerState.PlayerSkillsState.CanDash.SetValue(!NoDashRooms.Contains(room));
        // Flip blocks swap on every dash, also in other rooms: start each room from its designed state.
        GetTree().CallGroup("flip_blocks", "ResetState");

        var title = room < RoomTitles.Length ? RoomTitles[room] : _rooms[room].Name.ToString();
        _title.Text = $"{room + 1}. {title}";
        _titleTime = 2.5f;
    }

    private void SkipToRoom(int room)
    {
        var checkpoint = _rooms[room].GetChildren().OfType<Checkpoint>().FirstOrDefault();
        if (checkpoint == null || !_gameManager.Player.Enabled)
        {
            return;
        }

        _gameManager.SetCurrentCheckpointAndSave(checkpoint);
        _gameManager.Player.Velocity = Vector2.Zero;
        _gameManager.Player.GlobalPosition = checkpoint.GlobalPosition;
        GetTree().CallGroup("reset_on_respawn", "ResetState");
        _cameraManager.Camera?.JumpToTarget();
    }

    /// <summary>Called by the goal at the end of the last room.</summary>
    public void OnPlayerReachedGoal(Node2D body)
    {
        if (!body.IsInGroup("player") || !_running)
        {
            return;
        }

        _running = false;
        var total = _deathsPerRoom.Values.Sum();
        var lines = new List<string>
        {
            "You made it!",
            "",
            $"Time  {FormatTime(_time)}",
            $"Deaths  {total}"
        };
        var berries = GetTree().GetNodesInGroup("berries").OfType<Berry>().ToList();
        if (berries.Count > 0)
        {
            GetTree().CallGroup("berries", "Keep");
            lines.Add($"Berries  {berries.Count(b => b.Collected)} / {berries.Count}");
        }
        if (total > 0)
        {
            var worst = _deathsPerRoom.OrderByDescending(kv => kv.Value).First();
            var title = worst.Key < RoomTitles.Length ? RoomTitles[worst.Key] : _rooms[worst.Key].Name.ToString();
            lines.Add($"Toughest: {worst.Key + 1}. {title} ({worst.Value})");
        }

        ShowPanel(string.Join("\n", lines));
    }

    private static string FormatTime(double seconds)
    {
        var minutes = (int)(seconds / 60);
        return $"{minutes}:{seconds - minutes * 60:00.0}";
    }

    private void BuildHud()
    {
        var font = GD.Load<FontFile>("res://assets/fonts/PeaberryBase.ttf");
        _hud = new CanvasLayer { Layer = 5 };
        AddChild(_hud);

        _title = MakeLabel(font, new Vector2(6, 4));
        _title.Modulate = new Color(1, 1, 1, 0);
        _hud.AddChild(_title);

        _timer = MakeLabel(font, new Vector2(270, 4));
        _timer.Modulate = new Color(1, 1, 1, 0.6f);
        _hud.AddChild(_timer);
    }

    private void ShowPanel(string text)
    {
        var font = GD.Load<FontFile>("res://assets/fonts/PeaberryBase.ttf");
        var panel = new ColorRect { Color = new Color(0, 0, 0, 0.7f), Position = new Vector2(70, 40), Size = new Vector2(180, 100) };
        _hud.AddChild(panel);
        var label = MakeLabel(font, Vector2.Zero);
        label.Size = panel.Size;
        label.HorizontalAlignment = HorizontalAlignment.Center;
        label.VerticalAlignment = VerticalAlignment.Center;
        label.Text = text;
        panel.AddChild(label);
    }

    private static Label MakeLabel(Font font, Vector2 position)
    {
        var label = new Label { Position = position };
        label.AddThemeFontOverride("font", font);
        label.AddThemeFontSizeOverride("font_size", 8);
        label.AddThemeColorOverride("font_shadow_color", new Color(0, 0, 0, 0.6f));
        label.AddThemeConstantOverride("shadow_offset_x", 1);
        label.AddThemeConstantOverride("shadow_offset_y", 1);
        return label;
    }
}
