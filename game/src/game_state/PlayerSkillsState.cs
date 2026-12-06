namespace Theadventureofhink.game_state;

public class PlayerSkillsState
{
    public BooleanState CanDoubleJump = new();
    public BooleanState CanWallJump = new();
    public BooleanState CanClimbWalls = new();
    public BooleanState CanDash = new();

    /// <summary>The saw blade boomerang emblem, found in the old fort.</summary>
    public BooleanState CanThrowBoomerang = new();

    /// <summary>The boomerang's upgrade, found on the storm peak: throw again to be pulled to a stuck blade.</summary>
    public BooleanState CanBoomerangPull = new();
}