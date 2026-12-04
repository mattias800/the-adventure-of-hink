using Godot;
using Theadventureofhink.autoloads;

namespace Theadventureofhink.entities.challenge;

/// <summary>
/// A block that shakes when Hink stands on it, then falls until it lands on the ground (and stays
/// there, as a new platform) or falls out of sight. Like Celeste's falling blocks, it is a platform
/// to use quickly, and a way to build a step where there was none. It lands on tiles of the level's
/// Ground and Spikes layers. Back in place when the player respawns. Place it at its top-left
/// corner; drawn in code.
/// </summary>
public partial class FallingBlock : Node2D
{
    [Export] public Vector2 Size = new(24, 8);
    [Export] public float ShakeTime = 0.35f;
    [Export] public float MaxFallSpeed = 250f;
    [Export] public float FallDistanceLimit = 400f;

    private static readonly Color BlockColor = new(0.6f, 0.55f, 0.75f);

    private enum FallState
    {
        Waiting,
        Shaking,
        Falling,
        Landed,
        Gone
    }

    private GameManager _gameManager;
    private AnimatableBody2D _body;
    private CollisionShape2D _shape;
    private Area2D _top;
    private TileMapLayer[] _layers = [];
    private float _gravity;

    private FallState _state;
    private float _time;
    private float _fallen;
    private float _speed;

    private FallState _savedState;
    private float _savedTime;
    private float _savedFallen;
    private float _savedSpeed;

    public override void _Ready()
    {
        _gameManager = GetNode<GameManager>(Singletons.GameManager);
        _gravity = (float)ProjectSettings.GetSetting("physics/2d/default_gravity");
        AddToGroup("reset_on_respawn");
        AddToGroup("search_state");

        _body = new AnimatableBody2D();
        _shape = new CollisionShape2D
        {
            Shape = new RectangleShape2D { Size = Size },
            Position = Size / 2
        };
        _body.AddChild(_shape);
        AddChild(_body);

        // Senses Hink standing on top. Layer 0: the player's squish rays collide with areas.
        _top = new Area2D { CollisionLayer = 0, CollisionMask = 1, Monitorable = false };
        _top.AddChild(new CollisionShape2D
        {
            Shape = new RectangleShape2D { Size = new Vector2(Size.X, 4) },
            Position = new Vector2(Size.X / 2, -2)
        });
        _body.AddChild(_top);

        Callable.From(FindLayers).CallDeferred();
    }

    private void FindLayers()
    {
        var scene = GetTree().CurrentScene;
        _layers = [scene.GetNodeOrNull<TileMapLayer>("Ground"), scene.GetNodeOrNull<TileMapLayer>("Spikes")];
    }

    public override void _PhysicsProcess(double delta)
    {
        var dt = (float)delta;
        _time += dt;
        switch (_state)
        {
            case FallState.Waiting:
                var player = _gameManager.Player;
                if (player != null && player.Enabled && player.IsOnFloor() && _top.OverlapsBody(player))
                {
                    _state = FallState.Shaking;
                    _time = 0;
                }

                break;
            case FallState.Shaking:
                if (_time >= ShakeTime)
                {
                    _state = FallState.Falling;
                    _speed = 0;
                }

                break;
            case FallState.Falling:
                _speed = Mathf.Min(_speed + _gravity * dt, MaxFallSpeed);
                var step = _speed * dt;
                var floor = DistanceToFloor(step);
                if (floor < step)
                {
                    _fallen += floor;
                    _state = FallState.Landed;
                }
                else
                {
                    _fallen += step;
                    if (_fallen > FallDistanceLimit)
                    {
                        _state = FallState.Gone;
                        _shape.SetDeferred(CollisionShape2D.PropertyName.Disabled, true);
                    }
                }

                break;
        }

        var shake = _state == FallState.Shaking ? new Vector2(Mathf.Sin(_time * 90f), 0) : Vector2.Zero;
        _body.Position = new Vector2(0, _fallen) + shake;
        QueueRedraw();
    }

    /// <summary>How far the block can still fall (up to <paramref name="max"/>) before it hits a tile.</summary>
    private float DistanceToFloor(float max)
    {
        var bottom = GlobalPosition.Y + _fallen + Size.Y;
        var best = max;
        foreach (var layer in _layers)
        {
            if (layer == null)
            {
                continue;
            }

            for (var x = GlobalPosition.X + 1; x < GlobalPosition.X + Size.X; x += 4)
            {
                // The first tile row the block's bottom would enter.
                var cell = layer.LocalToMap(layer.ToLocal(new Vector2(x, bottom + 0.01f)));
                var end = layer.LocalToMap(layer.ToLocal(new Vector2(x, bottom + max)));
                for (var y = cell.Y; y <= end.Y; y++)
                {
                    if (layer.GetCellSourceId(new Vector2I(cell.X, y)) == -1)
                    {
                        continue;
                    }

                    var top = layer.ToGlobal(layer.MapToLocal(new Vector2I(cell.X, y))).Y - layer.TileSet.TileSize.Y / 2f;
                    best = Mathf.Min(best, Mathf.Max(0, top - bottom));
                    break;
                }
            }
        }

        return best;
    }

    /// <summary>Back in place. Called when the player respawns.</summary>
    public void ResetState()
    {
        _state = FallState.Waiting;
        _fallen = 0;
        _speed = 0;
        _time = 0;
        _shape?.SetDeferred(CollisionShape2D.PropertyName.Disabled, false);
        if (_body != null)
        {
            _body.Position = Vector2.Zero;
        }
    }

    public void SaveSearchState()
    {
        (_savedState, _savedTime, _savedFallen, _savedSpeed) = (_state, _time, _fallen, _speed);
    }

    public void RestoreSearchState()
    {
        (_state, _time, _fallen, _speed) = (_savedState, _savedTime, _savedFallen, _savedSpeed);
        _shape.SetDeferred(CollisionShape2D.PropertyName.Disabled, _state == FallState.Gone);
        _body.Position = new Vector2(0, _fallen);
    }

    public override void _Draw()
    {
        if (_state == FallState.Gone)
        {
            return;
        }

        var rect = new Rect2(_body.Position, Size);
        DrawRect(rect, BlockColor);
        DrawRect(rect.Grow(-0.5f), BlockColor.Darkened(0.45f), false, 1f);
        // Cracks, so it reads as something that will give way.
        var p = rect.Position;
        for (var x = 6f; x < Size.X - 2; x += 8)
        {
            DrawLine(p + new Vector2(x, 1), p + new Vector2(x - 2, Size.Y / 2), BlockColor.Darkened(0.35f), 1f);
        }
    }
}
