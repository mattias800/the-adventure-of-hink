using Godot;
using Theadventureofhink.autoloads;

namespace Theadventureofhink.entities.crumbling_platform;

/// <summary>
/// Charred planks that hold for a moment after Hink lands on them, then break and fall away.
/// They come back after <see cref="RespawnTime"/>, or at once when the player respawns.
/// Like a bridge, Hink can jump up through them from below. Built in code: set <see cref="Width"/>
/// (tiles) and place the node at the platform's top-left corner.
/// </summary>
public partial class CrumblingPlatform : Node2D
{
    [Export] public int Width = 4;
    [Export] public float ShakeTime = 0.5f;
    [Export] public float RespawnTime = 2.5f;

    private static readonly Texture2D Planks = GD.Load<Texture2D>("res://assets/desertDungeon_.png");
    private static readonly Color Charred = new(0.55f, 0.4f, 0.36f);

    private enum PlatformState
    {
        Solid,
        Shaking,
        Gone
    }

    private PlatformState _state = PlatformState.Solid;
    private float _time;
    private StaticBody2D _body;
    private CollisionShape2D _shape;
    private Node2D _sprites;
    private AudioStreamPlayer2D _crackSound;
    private GameManager _gameManager;
    private readonly RandomNumberGenerator _rng = new();

    public override void _Ready()
    {
        _gameManager = GetNode<GameManager>(Singletons.GameManager);
        AddToGroup("reset_on_respawn");

        _sprites = new Node2D();
        AddChild(_sprites);
        for (var i = 0; i < Width; i++)
        {
            // The 4-tile plank in row 0 of the bridge tiles: left end, two middles, right end.
            var column = i == 0 ? 2 : i == Width - 1 ? 5 : 3 + i % 2;
            _sprites.AddChild(new Sprite2D
            {
                Texture = Planks,
                RegionEnabled = true,
                RegionRect = new Rect2(column * 8, 0, 8, 8),
                Centered = false,
                Position = new Vector2(i * 8, 0),
                Modulate = Charred
            });
        }

        _body = new StaticBody2D();
        AddChild(_body);
        _shape = new CollisionShape2D
        {
            Shape = new RectangleShape2D { Size = new Vector2(Width * 8, 6) },
            Position = new Vector2(Width * 4, 3),
            OneWayCollision = true
        };
        _body.AddChild(_shape);

        _crackSound = new AudioStreamPlayer2D
        {
            Stream = GD.Load<AudioStream>("res://src/features/boomerang/audio/Arrow_Hit_Wood_01.wav"),
            VolumeDb = -6,
            PitchScale = 0.7f
        };
        AddChild(_crackSound);
    }

    public override void _PhysicsProcess(double delta)
    {
        _time += (float)delta;
        switch (_state)
        {
            case PlatformState.Solid:
                if (PlayerIsStandingOnMe())
                {
                    _state = PlatformState.Shaking;
                    _time = 0;
                    _crackSound.Play();
                }

                break;
            case PlatformState.Shaking:
                _sprites.Position = new Vector2(_rng.RandiRange(-1, 1), _rng.RandiRange(0, 1));
                if (_time >= ShakeTime)
                {
                    Break();
                }

                break;
            case PlatformState.Gone:
                _sprites.Position += new Vector2(0, 60 * (float)delta);
                _sprites.Modulate = new Color(1, 1, 1, Mathf.Max(0, 1 - _time * 3));
                if (_time >= RespawnTime && !PlayerOverlapsMe())
                {
                    ResetState();
                }

                break;
        }
    }

    /// <summary>Back to solid and whole. Called when the player respawns, and by the playtest bot.</summary>
    public void ResetState()
    {
        _state = PlatformState.Solid;
        _time = 0;
        _sprites.Position = Vector2.Zero;
        _sprites.Modulate = Colors.White;
        _shape.SetDeferred(CollisionShape2D.PropertyName.Disabled, false);
    }

    private void Break()
    {
        _state = PlatformState.Gone;
        _time = 0;
        _shape.SetDeferred(CollisionShape2D.PropertyName.Disabled, true);
    }

    private bool PlayerIsStandingOnMe()
    {
        var player = _gameManager.Player;
        if (player == null || !player.IsOnFloor())
        {
            return false;
        }

        // The player's body is an 8x8 box around its origin.
        var p = player.GlobalPosition - GlobalPosition;
        return p.X > -4 && p.X < Width * 8 + 4 && Mathf.Abs(p.Y + 4) < 2;
    }

    private bool PlayerOverlapsMe()
    {
        var player = _gameManager.Player;
        if (player == null)
        {
            return false;
        }

        var p = player.GlobalPosition - GlobalPosition;
        return p.X > -4 && p.X < Width * 8 + 4 && p.Y > -4 && p.Y < 10;
    }
}
