using Godot;
using Theadventureofhink.autoloads;
using Theadventureofhink.game_state;
using Theadventureofhink.features.world_map;

/// <summary>
/// The sealed door into the mountain, on the world map. It is there from the moment Hink reaches the
/// valley, with one lamp per keystone: a lamp lights when its chapter is done, and when all are lit
/// the door opens (its portal shows). Drawn in code.
/// </summary>
public partial class SealDoor : Node2D
{
    /// <summary>The keystone chapters, one lamp each, comma separated.</summary>
    [Export] public string Keystones = "sunken_ruins,dying_north,storm_peak";

    private bool[] _lit = [];
    private bool _open;

    public override void _Ready()
    {
        var state = GetNode<GameStateManager>(Singletons.GameStateManager).GameState;
        var ids = Keystones.Split(',', System.StringSplitOptions.RemoveEmptyEntries | System.StringSplitOptions.TrimEntries);
        _lit = new bool[ids.Length];
        for (var i = 0; i < ids.Length; i++)
        {
            _lit[i] = MapRequirements.IsDone(state, ids[i]);
        }

        _open = MapRequirements.Met(state, Keystones);
        QueueRedraw();
    }

    public override void _Draw()
    {
        // The door: a dark arch in the rock, 12 px wide.
        var stone = new Color(0.42f, 0.4f, 0.48f);
        DrawRect(new Rect2(-7, -9, 14, 15), stone);
        DrawRect(new Rect2(-5, -6, 10, 12), _open ? new Color(0.05f, 0.04f, 0.08f) : new Color(0.3f, 0.28f, 0.35f));
        DrawCircle(new Vector2(0, -6), 5, _open ? new Color(0.05f, 0.04f, 0.08f) : new Color(0.3f, 0.28f, 0.35f));
        if (!_open)
        {
            DrawLine(new Vector2(0, -10), new Vector2(0, 6), new Color(0.2f, 0.18f, 0.24f), 1);
        }

        // The lamps above the door.
        for (var i = 0; i < _lit.Length; i++)
        {
            var at = new Vector2((i - (_lit.Length - 1) / 2f) * 6f, -14f);
            DrawCircle(at, 2.5f, new Color(0.12f, 0.1f, 0.14f));
            DrawCircle(at, 1.8f, _lit[i] ? new Color(0.55f, 0.95f, 1f) : new Color(0.25f, 0.24f, 0.3f));
            if (_lit[i])
            {
                DrawCircle(at, 4f, new Color(0.55f, 0.95f, 1f, 0.2f));
            }
        }
    }
}
