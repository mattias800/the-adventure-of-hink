using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Theadventureofhink.autoloads;
using Theadventureofhink.game_state;

namespace Theadventureofhink.features.world_map;

/// <summary>
/// One road on the path map, from a stop to the next (built by tools/world_map/build.py). It opens
/// when <see cref="Requires"/> is met; the first time it is open, it is drawn in front of the player
/// (<see cref="Reveal"/>), and until then its "Closed" layer (felled trees, a palisade) stands there.
/// </summary>
public partial class MapPath : Node2D
{
    [Export] public string Requires = "";

    /// <summary>The cell centres along the road, from one stop to the other.</summary>
    [Export] public Vector2[] Points = [];

    private GameStateManager _gameStateManager;

    private ChaptersState Chapters => _gameStateManager.GameState.ChaptersState;

    private string SeenId => $"path:{Name}";

    public bool IsOpen => MapRequirements.Met(_gameStateManager.GameState, Requires);

    /// <summary>Open, and already drawn: Hink can walk it.</summary>
    public bool IsWalkable => IsOpen && !NeedsReveal;

    /// <summary>Open, but not yet shown to the player.</summary>
    public bool NeedsReveal => IsOpen && Requires != "" && !Chapters.Seen.Contains(SeenId);

    public Vector2 Start => Points[0];
    public Vector2 End => Points[^1];

    public override void _Ready()
    {
        _gameStateManager = GetNode<GameStateManager>(Singletons.GameStateManager);
        SetLayersVisible(IsWalkable);
    }

    private void SetLayersVisible(bool open)
    {
        foreach (var name in new[] { "Road", "Bridge" })
        {
            if (GetNodeOrNull<CanvasItem>(name) is { } layer)
            {
                layer.Visible = open;
            }
        }

        if (GetNodeOrNull<CanvasItem>("Closed") is { } closed)
        {
            closed.Visible = !open;
        }
    }

    /// <summary>True if one end of the road is at this point.</summary>
    public bool EndsAt(Vector2 at) => Start.DistanceTo(at) < 2 || End.DistanceTo(at) < 2;

    /// <summary>The points from the end at <paramref name="at"/> to the other end.</summary>
    public List<Vector2> From(Vector2 at) => Start.DistanceTo(at) < 2 ? Points.ToList() : Points.Reverse().ToList();

    /// <summary>
    /// Draws the road in, cell by cell, from the end nearest <paramref name="from"/>, with
    /// <paramref name="focus"/> moving along so the camera follows.
    /// </summary>
    public async Task Reveal(Vector2 from, Node2D focus)
    {
        var layers = new[] { "Road", "Bridge" }.Select(n => GetNodeOrNull<TileMapLayer>(n)).Where(l => l != null).ToList();
        var tiles = layers.Select(l => l.GetUsedCells().ToDictionary(c => c,
            c => (l.GetCellSourceId(c), l.GetCellAtlasCoords(c), l.GetCellAlternativeTile(c)))).ToList();
        foreach (var l in layers)
        {
            l.Clear();
            l.Visible = true;
        }

        if (GetNodeOrNull<CanvasItem>("Closed") is { } closed)
        {
            closed.Visible = false;
        }

        var points = Start.DistanceTo(from) <= End.DistanceTo(from) ? Points.ToList() : Points.Reverse().ToList();
        foreach (var p in points)
        {
            var cell = new Vector2I(Mathf.FloorToInt(p.X / 16), Mathf.FloorToInt(p.Y / 16));
            focus.GlobalPosition = p;
            for (var i = 0; i < layers.Count; i++)
            {
                if (tiles[i].TryGetValue(cell, out var t))
                {
                    layers[i].SetCell(cell, t.Item1, t.Item2, t.Item3);
                }
            }

            await ToSignal(GetTree().CreateTimer(0.09), Timer.SignalName.Timeout);
        }

        Chapters.SeeOnce(SeenId);
    }
}
