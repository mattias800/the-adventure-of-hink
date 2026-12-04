using Godot;
using Theadventureofhink.autoloads;

namespace Theadventureofhink.entities.challenge;

/// <summary>
/// A block on a track, like Celeste's zip movers: when Hink stands on it, it shoots to the end of its
/// track, stops with a jolt, waits, and crawls back. Jumping off while it moves keeps its speed (Godot
/// adds the platform's velocity when Hink leaves it), so a jump at the right moment goes far.
/// Place it at its top-left corner; <see cref="Target"/> is where its top-left corner goes. Drawn in code.
/// </summary>
public partial class ZipMover : Node2D
{
    [Export] public Vector2 Size = new(24, 8);

    /// <summary>Where the block's top-left corner goes, relative to its start.</summary>
    [Export] public Vector2 Target = new(64, 0);

    [Export] public float MaxSpeed = 260f;
    [Export] public float Acceleration = 900f;
    [Export] public float ReturnSpeed = 40f;
    [Export] public float PauseTime = 0.5f;

    private static readonly Color BlockColor = new(0.95f, 0.65f, 0.25f);
    private static readonly Color TrackColor = new(0.6f, 0.5f, 0.4f, 0.6f);

    private enum ZipState
    {
        Waiting,
        Going,
        Paused,
        Returning
    }

    private GameManager _gameManager;
    private AnimatableBody2D _body;
    private Area2D _top;
    private AudioStreamPlayer2D _sound;

    private ZipState _state;
    private float _offset; // 0 at the start, 1 at the target
    private float _speed;
    private float _time;

    private ZipState _savedState;
    private float _savedOffset;
    private float _savedSpeed;
    private float _savedTime;

    private float Length => Target.Length();

    public override void _Ready()
    {
        _gameManager = GetNode<GameManager>(Singletons.GameManager);
        AddToGroup("reset_on_respawn");
        AddToGroup("search_state");

        _body = new AnimatableBody2D();
        _body.AddChild(new CollisionShape2D
        {
            Shape = new RectangleShape2D { Size = Size },
            Position = Size / 2
        });
        AddChild(_body);

        // Senses Hink standing on top. Layer 0: the player's squish rays collide with areas.
        _top = new Area2D { CollisionLayer = 0, CollisionMask = 1, Monitorable = false };
        _top.AddChild(new CollisionShape2D
        {
            Shape = new RectangleShape2D { Size = new Vector2(Size.X, 4) },
            Position = new Vector2(Size.X / 2, -2)
        });
        _body.AddChild(_top);

        _sound = new AudioStreamPlayer2D
        {
            Stream = GD.Load<AudioStream>("res://src/features/boomerang/audio/Arrow_Hit_Wood_01.wav"),
            VolumeDb = -4,
            PitchScale = 0.6f
        };
        _body.AddChild(_sound);
    }

    public override void _PhysicsProcess(double delta)
    {
        var dt = (float)delta;
        _time += dt;
        switch (_state)
        {
            case ZipState.Waiting:
                var player = _gameManager.Player;
                if (player != null && player.Enabled && player.IsOnFloor() && _top.OverlapsBody(player))
                {
                    _state = ZipState.Going;
                    _speed = 0;
                }

                break;
            case ZipState.Going:
                _speed = Mathf.Min(_speed + Acceleration * dt, MaxSpeed);
                _offset += _speed * dt / Length;
                if (_offset >= 1)
                {
                    _offset = 1;
                    _state = ZipState.Paused;
                    _time = 0;
                    _sound.Play();
                }

                break;
            case ZipState.Paused:
                if (_time >= PauseTime)
                {
                    _state = ZipState.Returning;
                }

                break;
            case ZipState.Returning:
                _offset -= ReturnSpeed * dt / Length;
                if (_offset <= 0)
                {
                    _offset = 0;
                    _state = ZipState.Waiting;
                }

                break;
        }

        _body.Position = Target * _offset;
        QueueRedraw();
    }

    /// <summary>Back at the start. Called when the player respawns.</summary>
    public void ResetState()
    {
        _state = ZipState.Waiting;
        _offset = 0;
        _speed = 0;
        if (_body != null)
        {
            _body.Position = Vector2.Zero;
        }
    }

    public void SaveSearchState()
    {
        (_savedState, _savedOffset, _savedSpeed, _savedTime) = (_state, _offset, _speed, _time);
    }

    public void RestoreSearchState()
    {
        (_state, _offset, _speed, _time) = (_savedState, _savedOffset, _savedSpeed, _savedTime);
        _body.Position = Target * _offset;
    }

    public override void _Draw()
    {
        // The track, from the block's centre at the start to its centre at the end.
        var from = Size / 2;
        DrawLine(from, from + Target, TrackColor, 1f);
        DrawCircle(from, 1.5f, TrackColor);
        DrawCircle(from + Target, 1.5f, TrackColor);

        var rect = new Rect2(Target * _offset, Size);
        var color = _state == ZipState.Waiting ? BlockColor : BlockColor.Lightened(0.25f);
        DrawRect(rect, color);
        DrawRect(rect.Grow(-0.5f), BlockColor.Darkened(0.4f), false, 1f);
        // A gear in the middle, turning while it moves.
        var c = rect.GetCenter();
        var r = Mathf.Min(Size.X, Size.Y) / 2 - 1.5f;
        var angle = _offset * 12f;
        DrawArc(c, r, 0, Mathf.Tau, 12, BlockColor.Darkened(0.5f), 1f);
        DrawLine(c, c + Vector2.FromAngle(angle) * r, BlockColor.Darkened(0.5f), 1f);
    }
}
