using Godot;
using Theadventureofhink.autoloads;

namespace Theadventureofhink.entities.challenge;

/// <summary>
/// A block that swaps between solid and ghost every time Hink dashes. Red blocks start solid and blue
/// ones start as ghosts, so each dash swaps which colour you can stand on. A block that turns solid
/// while Hink is inside it waits until he is out. Back to its start state when the player respawns
/// or enters a new room (see <see cref="Theadventureofhink.world.challenges.ChallengeRooms"/>).
/// Place it at its top-left corner and set <see cref="Size"/> in pixels. Drawn in code.
/// </summary>
public partial class FlipBlock : Node2D
{
    [Export] public Vector2 Size = new(8, 8);

    /// <summary>Red blocks start solid, blue blocks start as ghosts.</summary>
    [Export] public bool Red = true;

    private static readonly Color RedColor = new(0.9f, 0.3f, 0.35f);
    private static readonly Color BlueColor = new(0.3f, 0.55f, 1f);

    private GameManager _gameManager;
    private CollisionShape2D _shape;
    private Area2D _area;
    private bool _wantSolid;
    private bool _solid;

    private Color Color => Red ? RedColor : BlueColor;

    public override void _Ready()
    {
        _gameManager = GetNode<GameManager>(Singletons.GameManager);
        AddToGroup("reset_on_respawn");
        AddToGroup("flip_blocks");
        AddToGroup("search_state");

        var body = new StaticBody2D();
        _shape = new CollisionShape2D
        {
            Shape = new RectangleShape2D { Size = Size },
            Position = Size / 2
        };
        body.AddChild(_shape);
        AddChild(body);

        // Senses Hink inside the block (a little smaller, so standing next to it doesn't count).
        // Layer 0: the player's squish rays collide with areas.
        _area = new Area2D { CollisionLayer = 0, CollisionMask = 1, Monitorable = false };
        _area.AddChild(new CollisionShape2D
        {
            Shape = new RectangleShape2D { Size = Size - new Vector2(2, 2) },
            Position = Size / 2
        });
        AddChild(_area);

        _gameManager.Player.PlayerDashStarted += OnPlayerDashStarted;
        ResetState();
    }

    public override void _ExitTree()
    {
        // The player lives on after this level is gone.
        _gameManager.Player.PlayerDashStarted -= OnPlayerDashStarted;
    }

    private void OnPlayerDashStarted(Vector2 direction)
    {
        _wantSolid = !_wantSolid;
        if (!_wantSolid)
        {
            SetSolid(false);
        }
    }

    public override void _PhysicsProcess(double delta)
    {
        if (_wantSolid && !_solid && !_area.OverlapsBody(_gameManager.Player))
        {
            SetSolid(true);
        }
    }

    /// <summary>Back to the start state. Called when the player respawns, and by the playtest bot.</summary>
    public void ResetState()
    {
        _wantSolid = Red;
        SetSolid(Red && !(_area?.OverlapsBody(_gameManager.Player) ?? false));
    }

    private bool _savedWantSolid;

    /// <summary>For the playtest bot: each try of a search starts from the colours at its start.</summary>
    public void SaveSearchState() => _savedWantSolid = _wantSolid;

    public void RestoreSearchState()
    {
        _wantSolid = _savedWantSolid;
        SetSolid(_wantSolid && !_area.OverlapsBody(_gameManager.Player));
    }

    private void SetSolid(bool solid)
    {
        _solid = solid;
        _shape.SetDeferred(CollisionShape2D.PropertyName.Disabled, !solid);
        QueueRedraw();
    }

    public override void _Draw()
    {
        var rect = new Rect2(Vector2.Zero, Size);
        if (_solid)
        {
            DrawRect(rect, new Color(Color, 0.85f));
            DrawRect(rect.Grow(-0.5f), Color.Lightened(0.5f), false, 1f);
        }
        else
        {
            // A ghost: a faint fill and a dotted edge.
            DrawRect(rect, new Color(Color, 0.12f));
            DrawDashedLine(rect.Position, rect.Position + new Vector2(Size.X, 0), new Color(Color, 0.7f), 1f, 2f);
            DrawDashedLine(rect.Position + new Vector2(0, Size.Y), rect.End, new Color(Color, 0.7f), 1f, 2f);
            DrawDashedLine(rect.Position, rect.Position + new Vector2(0, Size.Y), new Color(Color, 0.7f), 1f, 2f);
            DrawDashedLine(rect.Position + new Vector2(Size.X, 0), rect.End, new Color(Color, 0.7f), 1f, 2f);
            if (_wantSolid)
            {
                // Waiting for Hink to get out before turning solid.
                DrawRect(rect.Grow(-1.5f), new Color(Color, 0.5f), false, 1f);
            }
        }
    }
}
