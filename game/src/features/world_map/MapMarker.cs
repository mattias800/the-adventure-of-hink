using Godot;
using Theadventureofhink.autoloads;
using Theadventureofhink.game_state;
using Theadventureofhink.features.world_map;

/// <summary>
/// The spot that marks a place on the world map, like the level dots in Super Mario World. The next
/// place the story leads to (its chapter not done, everything before it done) is bright and pulses;
/// done places are blue; places outside the story (forests, fields), and story places that come
/// later, are plain.
/// </summary>
public partial class MapMarker : Node2D
{
    /// <summary>The chapter this place is, or empty for a place outside the story.</summary>
    [Export] public string Chapter = "";

    /// <summary>What must be done before this place is next (see MapRequirements).</summary>
    [Export] public string After = "";

    private enum Kind { Plain, Next, Done, Later }

    private Kind _kind = Kind.Plain;
    private double _time;

    private static readonly Color Outline = new(0.12f, 0.1f, 0.14f);

    public override void _Ready()
    {
        var state = GetNode<GameStateManager>(Singletons.GameStateManager).GameState;
        if (!string.IsNullOrEmpty(Chapter))
        {
            _kind = MapRequirements.IsDone(state, Chapter) ? Kind.Done
                : MapRequirements.Met(state, After) ? Kind.Next
                : Kind.Later;
        }

        QueueRedraw();
    }

    public override void _Process(double delta)
    {
        if (_kind == Kind.Next)
        {
            _time += delta;
            QueueRedraw();
        }
    }

    public override void _Draw()
    {
        var (fill, radius) = _kind switch
        {
            Kind.Next => (new Color(1f, 0.78f, 0.25f), 4.5f + 0.8f * Mathf.Sin((float)_time * 4f)),
            Kind.Done => (new Color(0.35f, 0.6f, 1f), 4f),
            _ => (new Color(0.95f, 0.92f, 0.85f), 3.5f),
        };

        if (_kind == Kind.Next)
        {
            DrawCircle(Vector2.Zero, radius + 3f, new Color(1f, 0.85f, 0.4f, 0.25f));
        }

        DrawCircle(Vector2.Zero, radius + 1f, Outline);
        DrawCircle(Vector2.Zero, radius, fill);
        DrawCircle(new Vector2(-1f, -1.5f), radius * 0.35f, new Color(1f, 1f, 1f, 0.5f));
    }
}
