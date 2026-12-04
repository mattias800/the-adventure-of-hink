using Godot;
using Theadventureofhink.autoloads;

namespace Theadventureofhink.entities.challenge;

/// <summary>
/// A starry block that is solid, except to a dash: dash into it and Hink flies straight through it at
/// dash speed, however wide it is, and comes out with the dash back (like Celeste's dream blocks).
/// If he comes out against a wall, he's stuck and dies. Place it at its top-left corner; drawn in code.
/// </summary>
public partial class DashBlock : Node2D
{
    [Export] public Vector2 Size = new(24, 24);

    private static readonly Color Fill = new(0.08f, 0.06f, 0.16f);
    private static readonly Color Edge = new(0.75f, 0.85f, 1f);

    private GameManager _gameManager;
    private StaticBody2D _body;
    private bool _inside;
    private Vector2 _lastPlayerPosition;
    private float _time;
    private Vector2[] _stars = [];

    public override void _Ready()
    {
        _gameManager = GetNode<GameManager>(Singletons.GameManager);
        AddToGroup("reset_on_respawn");

        _body = new StaticBody2D();
        _body.AddChild(new CollisionShape2D
        {
            Shape = new RectangleShape2D { Size = Size },
            Position = Size / 2
        });
        AddChild(_body);

        var rng = new RandomNumberGenerator { Seed = (ulong)(GlobalPosition.X * 31 + GlobalPosition.Y) };
        _stars = new Vector2[(int)(Size.X * Size.Y / 40)];
        for (var i = 0; i < _stars.Length; i++)
        {
            _stars[i] = new Vector2(rng.RandfRange(2, Size.X - 2), rng.RandfRange(2, Size.Y - 2));
        }
    }

    private Rect2 BlockRect => new(GlobalPosition, Size);

    private static Rect2 PlayerRect(Vector2 position) => new(position - new Vector2(4, 4), new Vector2(8, 8));

    public override void _PhysicsProcess(double delta)
    {
        // The player node comes before the level in the tree, so it has already moved this frame.
        var dt = (float)delta;
        _time += dt;
        QueueRedraw();
        var player = _gameManager.Player;
        if (player == null || !player.Enabled)
        {
            return;
        }

        var controller = player.PlatformController;
        var position = player.GlobalPosition;
        var dashing = controller.CurrentStateName == "Dashing";

        if (!_inside)
        {
            // About to dash into the block: let him through from the next frame on.
            var next = PlayerRect(position + controller.DashDirection * controller.DashSpeed * dt * 1.5f);
            if (dashing && next.Intersects(BlockRect))
            {
                _inside = true;
                player.AddCollisionExceptionWith(_body);
                _lastPlayerPosition = position;
            }

            return;
        }

        if (PlayerRect(position).Intersects(BlockRect.Grow(-0.5f)))
        {
            // Inside: keep the dash going until he is out.
            if (!dashing || position.DistanceTo(_lastPlayerPosition) < 0.5f)
            {
                // Stopped inside, against something solid: stuck.
                Leave();
                _gameManager.RespawnPlayer();
                return;
            }

            controller.DashTimeLeft = Mathf.Max(controller.DashTimeLeft, dt * 1.5f);
            _lastPlayerPosition = position;
        }
        else if (!dashing || !PlayerRect(position + controller.DashDirection * controller.DashSpeed * dt * 1.5f)
                     .Intersects(BlockRect))
        {
            // Out the other side (or never got in): the dash comes back.
            if (_lastPlayerPosition != position && PlayerRect(_lastPlayerPosition).Intersects(BlockRect.Grow(-0.5f)))
            {
                controller.DashesLeft = controller.NumDashes;
                controller.WallGrabTimeLeft = controller.WallGrabTimeLimit;
            }

            Leave();
        }
    }

    private void Leave()
    {
        _inside = false;
        _gameManager.Player.RemoveCollisionExceptionWith(_body);
    }

    /// <summary>Called when the player respawns.</summary>
    public void ResetState()
    {
        if (_inside)
        {
            Leave();
        }
    }

    public override void _Draw()
    {
        var rect = new Rect2(Vector2.Zero, Size);
        DrawRect(rect, Fill);
        for (var i = 0; i < _stars.Length; i++)
        {
            var twinkle = 0.4f + 0.6f * Mathf.Abs(Mathf.Sin(_time * 2f + i * 1.7f));
            DrawRect(new Rect2(_stars[i].Floor(), Vector2.One), new Color(Edge, twinkle));
        }

        DrawRect(rect.Grow(-0.5f), Edge, false, 1f);
    }
}
