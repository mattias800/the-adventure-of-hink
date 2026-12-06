using Godot;
using Theadventureofhink.autoloads;

namespace Theadventureofhink.entities.challenge;

/// <summary>
/// A block that fades away and comes back on a timer (the dying north): solid for <see cref="OnTime"/>
/// seconds, then gone for <see cref="OffTime"/>. Blocks with <see cref="Opposite"/> set are solid while
/// the others are gone. It flickers just before it fades, and a block that comes back while Hink is
/// inside it waits until he is out. The clock restarts when the player respawns. Place it at its
/// top-left corner and set <see cref="Size"/> in pixels. Drawn in code.
/// </summary>
public partial class FadingBlock : Node2D
{
    [Export] public Vector2 Size = new(8, 8);
    [Export] public float OnTime = 2f;
    [Export] public float OffTime = 1.5f;
    [Export] public bool Opposite;

    private static readonly Color Color = new(0.62f, 0.66f, 0.58f);
    private const float Warning = 0.5f;

    private GameManager _gameManager;
    private CollisionShape2D _shape;
    private Area2D _area;
    private float _time;
    private bool _solid;

    public override void _Ready()
    {
        _gameManager = GetNode<GameManager>(Singletons.GameManager);
        AddToGroup("reset_on_respawn");
        AddToGroup("search_state");

        var body = new StaticBody2D();
        _shape = new CollisionShape2D { Shape = new RectangleShape2D { Size = Size }, Position = Size / 2 };
        body.AddChild(_shape);
        AddChild(body);

        // Layer 0: the player's squish rays collide with areas.
        _area = new Area2D { CollisionLayer = 0, CollisionMask = 1, Monitorable = false };
        _area.AddChild(new CollisionShape2D { Shape = new RectangleShape2D { Size = Size - new Vector2(2, 2) }, Position = Size / 2 });
        AddChild(_area);
        ResetState();
    }

    /// <summary>Where in its cycle the block is: solid in [0, OnTime), gone after.</summary>
    private float Phase => Mathf.PosMod(_time + (Opposite ? OnTime : 0), OnTime + OffTime);

    private bool WantSolid => Phase < OnTime;

    public override void _PhysicsProcess(double delta)
    {
        _time += (float)delta;
        if (!WantSolid && _solid)
        {
            SetSolid(false);
        }
        else if (WantSolid && !_solid && !_area.OverlapsBody(_gameManager.Player))
        {
            SetSolid(true);
        }

        QueueRedraw();
    }

    public void ResetState()
    {
        _time = 0;
        SetSolid(WantSolid && !(_area?.OverlapsBody(_gameManager.Player) ?? false));
    }

    private float _savedTime;

    /// <summary>For the playtest bot: each try of a search starts at the same point of the cycle.</summary>
    public void SaveSearchState() => _savedTime = _time;

    public void RestoreSearchState()
    {
        _time = _savedTime;
        SetSolid(WantSolid && !_area.OverlapsBody(_gameManager.Player));
    }

    private void SetSolid(bool solid)
    {
        _solid = solid;
        _shape.SetDeferred(CollisionShape2D.PropertyName.Disabled, !solid);
    }

    public override void _Draw()
    {
        var rect = new Rect2(Vector2.Zero, Size);
        if (_solid)
        {
            // Flickers in the last moment before it fades.
            var fading = OnTime - Phase < Warning;
            var alpha = fading && Mathf.PosMod(_time * 12, 2) < 1 ? 0.45f : 0.9f;
            DrawRect(rect, new Color(Color, alpha));
            DrawRect(rect.Grow(-0.5f), new Color(Color.Lightened(0.4f), alpha), false, 1f);
        }
        else
        {
            DrawRect(rect, new Color(Color, 0.08f));
            DrawDashedLine(rect.Position, rect.Position + new Vector2(Size.X, 0), new Color(Color, 0.4f), 1f, 2f);
        }
    }
}
