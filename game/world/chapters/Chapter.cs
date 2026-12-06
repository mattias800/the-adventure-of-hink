using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Theadventureofhink.autoloads;
using Theadventureofhink.game_state;

namespace Theadventureofhink.world.chapters;

/// <summary>
/// A story chapter: a chain of rooms built from ASCII maps by tools/challenge_rooms/build.py (see
/// world/chapters/README.md). Plays the chapter's dialogue (intro, story moments in rooms, outro),
/// applies each room's wind and darkness, hands out emblems, and at the exit marks the chapter done
/// and goes back to the world map. Run the scene directly (F6) to play it alone; Tab and Shift+Tab
/// skip rooms.
/// </summary>
public partial class Chapter : Node2D
{
    /// <summary>The id saved in <see cref="ChaptersState"/> when the chapter is done, such as "old_fort".</summary>
    [Export] public string ChapterId = "";

    [Export] public string Title = "";

    /// <summary>Emblems Hink has by this chapter (double_jump, wall_jump, climb, dash, boomerang, boomerang_pull).</summary>
    [Export] public string[] Skills = [];

    [Export] public Tracks.Track Music = Tracks.Track.HinkTheGame;

    /// <summary>The chapter's .dialogue file, with titles intro, outro and the rooms' story moments.</summary>
    [Export] public Resource Dialogue;

    /// <summary>Where the exit leads: the world map portal Hink comes out at.</summary>
    [Export] public Stage ExitStage = Stage.Overworld;

    [Export] public string ExitPortal = "";

    /// <summary>The world map portal Hink goes back to when he walks out through the first room's entry.</summary>
    [Export] public string EntryPortal = "";

    /// <summary>The last chapter: after the outro, the end screen, then back to the map.</summary>
    [Export] public bool Ending;

    // Per room, in the order of the nodes under Rooms.
    [Export] public string[] RoomTitles = [];
    [Export] public string[] RoomStories = [];
    [Export] public string[] RoomGrants = [];
    [Export] public float[] RoomWind = [];
    [Export] public float[] RoomGustOn = [];
    [Export] public float[] RoomGustOff = [];
    [Export] public int[] DarkRooms = [];
    [Export] public int[] NoDashRooms = [];

    private GameManager _gameManager;
    private GameStateManager _gameStateManager;
    private CameraManager _cameraManager;
    private CutsceneManager _cutsceneManager;

    private readonly List<Node2D> _rooms = new();
    private Node _lastCheckpoint;
    private int _currentRoom = -1;
    private bool _leaving;

    private float _wind;
    private float _gustOn;
    private float _gustOff;
    private float _gustTime;

    private CanvasLayer _hud;
    private Label _title;
    private float _titleTime;
    private CanvasModulate _darkness;
    private PointLight2D _light;
    private WindStreaks _streaks;

    private ChaptersState Chapters => _gameStateManager.GameState.ChaptersState;
    private PlayerSkillsState SkillsState => _gameStateManager.GameState.PlayerState.PlayerSkillsState;

    public override void _Ready()
    {
        _gameManager = GetNode<GameManager>(Singletons.GameManager);
        _gameStateManager = GetNode<GameStateManager>(Singletons.GameStateManager);
        _cameraManager = GetNode<CameraManager>(Singletons.CameraManager);
        _cutsceneManager = GetNode<CutsceneManager>(Singletons.CutsceneManager);

        // The emblems Hink has by now, so the chapter also works when run on its own. Never takes any away.
        foreach (var skill in Skills)
        {
            Grant(skill);
        }

        _rooms.AddRange(GetNode("Rooms").GetChildren().OfType<Node2D>());
        // The playtest search replays each try from the same gust phase.
        AddToGroup("search_state");
        GetNode<MusicManager>(Singletons.MusicManager).PlayTrack(Music);
        BuildHud();
    }

    public override void _ExitTree()
    {
        // The player lives on after the chapter: no wind, no lamp elsewhere.
        _gameManager.Player.PlatformController.Wind = Vector2.Zero;
        _light?.QueueFree();
    }

    public async void OnPlayerEnterScene()
    {
        ShowTitle(Title);
        // Replaying a finished chapter skips its story.
        if (!Chapters.IsCompleted(ChapterId) && Chapters.SeeOnce(ChapterId + ":intro"))
        {
            await Play("intro");
        }
    }

    public override void _Process(double delta)
    {
        if (_titleTime > 0)
        {
            _titleTime -= (float)delta;
            _title.Modulate = new Color(1, 1, 1, Mathf.Clamp(_titleTime, 0, 1));
        }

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

        UpdateWind((float)delta);
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (@event is InputEventKey { Pressed: true, Echo: false, Keycode: Key.Tab } key)
        {
            var next = Mathf.Clamp((_currentRoom < 0 ? 0 : _currentRoom) + (key.ShiftPressed ? -1 : 1), 0, _rooms.Count - 1);
            SkipToRoom(next);
            GetViewport().SetInputAsHandled();
        }
    }

    private async void EnterRoom(int room)
    {
        _currentRoom = room;
        if (NoDashRooms.Length > 0)
        {
            SkillsState.CanDash.SetValue(!NoDashRooms.Contains(room));
        }

        GetTree().CallGroup("flip_blocks", "ResetState");

        // A room granting "none" takes every emblem (the seal); rooms after it stay without them, also
        // after loading a save there. Going back before it (Shift+Tab) gives them back.
        if (RoomGrants.Contains("none"))
        {
            if (RoomGrants.Take(room + 1).Contains("none"))
            {
                RevokeAll();
            }
            else
            {
                foreach (var skill in Skills)
                {
                    Grant(skill);
                }
            }
        }

        _wind = At(RoomWind, room);
        _gustOn = At(RoomGustOn, room);
        _gustOff = At(RoomGustOff, room);
        _gustTime = 0;
        SetDark(DarkRooms.Contains(room));

        var grant = At(RoomGrants, room);
        var story = At(RoomStories, room);
        if (!string.IsNullOrEmpty(story) && !Chapters.IsCompleted(ChapterId) && Chapters.SeeOnce($"{ChapterId}:{story}"))
        {
            await Play(story);
        }

        if (!string.IsNullOrEmpty(grant) && grant != "none")
        {
            Grant(grant);
        }

        var title = At(RoomTitles, room);
        if (!string.IsNullOrEmpty(title))
        {
            ShowTitle(title);
        }
    }

    private static T At<T>(T[] array, int i) => i < array.Length ? array[i] : default;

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

    /// <summary>Called by the exit area at the last room's exit.</summary>
    public async void OnPlayerReachedExit(Node2D body)
    {
        if (!body.IsInGroup("player") || _leaving)
        {
            return;
        }

        _leaving = true;
        _gameManager.Player.PlatformController.Wind = Vector2.Zero;
        var firstTime = !Chapters.IsCompleted(ChapterId);
        if (firstTime)
        {
            await Play("outro");
        }

        Chapters.Complete(ChapterId);
        if (Ending)
        {
            if (firstTime)
            {
                await ShowEndScreen();
            }

            // After the end, the world map is open for what is left to find: with the emblems.
            foreach (var skill in Skills)
            {
                Grant(skill);
            }
        }

        _gameManager.LoadNextStageAndSave(ExitStage, ExitPortal);
    }

    /// <summary>Called by the area outside the first room's entry: back to the map, the chapter not done.</summary>
    public void OnPlayerLeftByEntrance(Node2D body)
    {
        if (!body.IsInGroup("player") || _leaving || string.IsNullOrEmpty(EntryPortal))
        {
            return;
        }

        _leaving = true;
        _gameManager.Player.PlatformController.Wind = Vector2.Zero;
        _gameManager.LoadNextStageAndSave(ExitStage, EntryPortal);
    }

    private async Task Play(string title)
    {
        if (Dialogue != null)
        {
            await _cutsceneManager.PlayFullDialogue(Dialogue, title, 0.3f);
        }
    }

    private void Grant(string skill)
    {
        var s = SkillsState;
        switch (skill)
        {
            case "double_jump": s.CanDoubleJump.SetValue(true); break;
            case "wall_jump": s.CanWallJump.SetValue(true); break;
            case "climb": s.CanClimbWalls.SetValue(true); break;
            case "dash": s.CanDash.SetValue(true); break;
            case "boomerang": s.CanThrowBoomerang.SetValue(true); break;
            case "boomerang_pull": s.CanBoomerangPull.SetValue(true); break;
            default: GD.PushError($"Chapter {ChapterId}: unknown skill {skill}"); break;
        }
    }

    private void RevokeAll()
    {
        var s = SkillsState;
        foreach (var skill in new[] { s.CanDoubleJump, s.CanWallJump, s.CanClimbWalls, s.CanDash, s.CanThrowBoomerang, s.CanBoomerangPull })
        {
            skill.SetValue(false);
        }
    }

    private float _savedGustTime;

    public void SaveSearchState() => _savedGustTime = _gustTime;

    public void RestoreSearchState() => _gustTime = _savedGustTime;

    private void UpdateWind(float delta)
    {
        var active = _wind != 0;
        if (active && _gustOn > 0)
        {
            _gustTime = Mathf.PosMod(_gustTime + delta, _gustOn + _gustOff);
            active = _gustTime < _gustOn;
        }

        var wind = _leaving || !active ? 0 : _wind;
        _gameManager.Player.PlatformController.Wind = new Vector2(wind, 0);
        _streaks.Wind = wind;
    }

    private void SetDark(bool dark)
    {
        if (dark && _darkness == null)
        {
            _darkness = new CanvasModulate { Color = new Color(0.12f, 0.12f, 0.2f) };
            AddChild(_darkness);
            var gradient = new Gradient();
            gradient.SetColor(0, new Color(1, 0.95f, 0.8f, 1));
            gradient.SetColor(1, new Color(1, 0.95f, 0.8f, 0));
            _light = new PointLight2D
            {
                Texture = new GradientTexture2D
                {
                    Gradient = gradient, Width = 128, Height = 128, Fill = GradientTexture2D.FillEnum.Radial,
                    FillFrom = new Vector2(0.5f, 0.5f), FillTo = new Vector2(0.5f, 0f)
                },
                Energy = 1.2f,
                Position = new Vector2(0, -4)
            };
            _gameManager.Player.AddChild(_light);
        }
        else if (!dark && _darkness != null)
        {
            _darkness.QueueFree();
            _darkness = null;
            _light.QueueFree();
            _light = null;
        }
    }

    private async Task ShowEndScreen()
    {
        _gameManager.Player.Disable();
        var panel = new ColorRect { Color = new Color(0, 0, 0, 0.85f), Position = Vector2.Zero, Size = new Vector2(320, 180) };
        _hud.AddChild(panel);
        var label = MakeLabel(Vector2.Zero);
        label.Size = panel.Size;
        label.HorizontalAlignment = HorizontalAlignment.Center;
        label.VerticalAlignment = VerticalAlignment.Center;
        label.Text = "The Adventure of Hink\n\nThe End\n\n(the skeleton: rough rooms, placeholder story)\n\nThank you for playing!";
        panel.AddChild(label);
        await ToSignal(GetTree().CreateTimer(6.0), Timer.SignalName.Timeout);
        panel.QueueFree();
    }

    private void ShowTitle(string text)
    {
        _title.Text = text;
        _titleTime = 2.5f;
    }

    private void BuildHud()
    {
        _hud = new CanvasLayer { Layer = 5 };
        AddChild(_hud);
        _title = MakeLabel(new Vector2(6, 4));
        _title.Modulate = new Color(1, 1, 1, 0);
        _hud.AddChild(_title);
        _streaks = new WindStreaks();
        _hud.AddChild(_streaks);
    }

    private static Label MakeLabel(Vector2 position)
    {
        var label = new Label { Position = position };
        label.AddThemeFontOverride("font", GD.Load<FontFile>("res://assets/fonts/PeaberryBase.ttf"));
        label.AddThemeFontSizeOverride("font_size", 8);
        label.AddThemeColorOverride("font_shadow_color", new Color(0, 0, 0, 0.6f));
        label.AddThemeConstantOverride("shadow_offset_x", 1);
        label.AddThemeConstantOverride("shadow_offset_y", 1);
        return label;
    }

    /// <summary>Thin streaks drifting across the screen while the wind blows.</summary>
    private partial class WindStreaks : Node2D
    {
        public float Wind;
        private readonly RandomNumberGenerator _rng = new();
        private readonly List<Vector3> _streaks = new(); // x, y, length

        public override void _Process(double delta)
        {
            if (Wind != 0 && _streaks.Count < Mathf.Abs(Wind) / 3)
            {
                var x = Wind > 0 ? -20f : 340f;
                _streaks.Add(new Vector3(x + _rng.RandfRange(-40, 40), _rng.RandfRange(0, 180), _rng.RandfRange(6, 16)));
            }

            for (var i = _streaks.Count - 1; i >= 0; i--)
            {
                var s = _streaks[i];
                s.X += (Wind == 0 ? 400 : Wind * 5) * (float)delta;
                _streaks[i] = s;
                if (s.X < -60 || s.X > 380)
                {
                    _streaks.RemoveAt(i);
                }
            }

            QueueRedraw();
        }

        public override void _Draw()
        {
            foreach (var s in _streaks)
            {
                DrawLine(new Vector2(s.X, s.Y), new Vector2(s.X + s.Z, s.Y), new Color(1, 1, 1, 0.35f), 1f);
            }
        }
    }
}
