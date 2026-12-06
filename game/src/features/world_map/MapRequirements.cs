using Theadventureofhink.game_state;

namespace Theadventureofhink.features.world_map;

/// <summary>
/// Story requirements on the world map: a comma-separated list of chapter ids from ChaptersState, such
/// as "old_fort,interlude". Empty: always met.
/// </summary>
public static class MapRequirements
{
    public static bool Met(GameState state, string requires)
    {
        foreach (var id in (requires ?? "").Split(',',
                     System.StringSplitOptions.RemoveEmptyEntries | System.StringSplitOptions.TrimEntries))
        {
            if (!IsDone(state, id))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>The broken bridge predates ChaptersState: older saves only have HasReachedFort.</summary>
    public static bool IsDone(GameState state, string id) =>
        state.ChaptersState.IsCompleted(id) ||
        (id == "broken_bridge" && state.WorldState.BrokenBridgeState.HasReachedFort.Value);
}
