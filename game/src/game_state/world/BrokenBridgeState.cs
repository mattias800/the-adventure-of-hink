namespace Theadventureofhink.game_state.world;

public class BrokenBridgeState
{
    /// <summary>Hink has seen the burned bridge (his first time in the level).</summary>
    public BooleanState HasSeenBrokenBridge = new();

    /// <summary>Hink has reached the fort on the far side.</summary>
    public BooleanState HasReachedFort = new();
}
