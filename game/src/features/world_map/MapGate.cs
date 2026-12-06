using Godot;
using Theadventureofhink.autoloads;
using Theadventureofhink.game_state;
using Theadventureofhink.features.world_map;

/// <summary>
/// Something on the world map that opens with the story: fallen trees, a palisade, a rope bridge.
/// Until <see cref="Requires"/> is met, the "Closed" tiles show and the "Body" blocks the way; after,
/// the "Open" tiles show (if any) and the way is free. Built by tools/world_map/build.py.
/// </summary>
public partial class MapGate : Node2D
{
    [Export] public string Requires = "";

    public override void _Ready()
    {
        var open = MapRequirements.Met(GetNode<GameStateManager>(Singletons.GameStateManager).GameState, Requires);

        if (GetNodeOrNull<CanvasItem>("Closed") is { } closed)
        {
            closed.Visible = !open;
        }

        if (GetNodeOrNull<CanvasItem>("Open") is { } opened)
        {
            opened.Visible = open;
        }

        if (open && GetNodeOrNull<StaticBody2D>("Body") is { } body)
        {
            body.CollisionLayer = 0;
        }
    }
}
