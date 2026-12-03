namespace Theadventureofhink.game_state.world;

public class Overworld01State
{
    public BooleanState HasEverVisited = new();

    /// <summary>Hink has seen the smoke over the village, after escaping through the windmill.</summary>
    public BooleanState HasSeenVillageSmoke = new();
}
