using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Theadventureofhink.autoloads;

namespace Theadventureofhink.features.world_map;

/// <summary>
/// The world map's roads (its <see cref="MapPath"/> children). Hink moves along them from stop to stop
/// (the OverworldController asks <see cref="RouteFrom"/>), and roads that have just opened are drawn
/// in front of the player when he comes back to the map (<see cref="RevealNewPaths"/>).
/// </summary>
public partial class PathMap : Node2D
{
    public IEnumerable<MapPath> Paths => GetChildren().OfType<MapPath>();

    public override void _Ready()
    {
        AddToGroup("path_map");
    }

    /// <summary>
    /// The points of the open road that leaves the stop at <paramref name="at"/> in the direction
    /// <paramref name="direction"/> (up, down, left or right), to the next stop; null if there is none.
    /// </summary>
    public List<Vector2> RouteFrom(Vector2 at, Vector2 direction)
    {
        foreach (var path in Paths.Where(p => p.IsWalkable && p.EndsAt(at)))
        {
            var points = path.From(at);
            if (points.Count > 1 && (points[1] - points[0]).Normalized().Dot(direction) > 0.7f)
            {
                return points;
            }
        }

        return null;
    }

    /// <summary>True if a place (a portal) is at this point.</summary>
    public bool IsPlace(Vector2 at) =>
        GetTree().GetNodesInGroup("portals").OfType<BlockingPortal>().Any(p => p.GetSpawnPosition().DistanceTo(at) < 2);

    public bool HasNewPaths => Paths.Any(p => p.NeedsReveal);

    /// <summary>
    /// Draws every road that has opened since the player last saw the map, nearest first: the camera
    /// glides to it, follows it as it is drawn, and comes back to Hink.
    /// </summary>
    public async Task RevealNewPaths(Node2D player)
    {
        var camera = GetNode<CameraManager>(Singletons.CameraManager);
        var focus = new Marker2D();
        GetTree().CurrentScene.AddChild(focus);
        var from = player.GlobalPosition;
        foreach (var path in Paths.Where(p => p.NeedsReveal)
                     .OrderBy(p => Mathf.Min(p.Start.DistanceTo(from), p.End.DistanceTo(from))).ToList())
        {
            var start = path.Start.DistanceTo(from) <= path.End.DistanceTo(from) ? path.Start : path.End;
            focus.GlobalPosition = start;
            await camera.PanTo(focus, Mathf.Clamp(start.DistanceTo(camera.Camera.GetScreenCenterPosition()) / 160f, 0.2f, 1.2f));
            await path.Reveal(from, focus);
            await ToSignal(GetTree().CreateTimer(0.3), Timer.SignalName.Timeout);
        }

        await camera.PanTo(player, Mathf.Clamp(focus.GlobalPosition.DistanceTo(from) / 160f, 0.2f, 1.2f));
        focus.QueueFree();
    }
}
