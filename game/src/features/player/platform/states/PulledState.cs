using Godot;
using Theadventureofhink.game_state;

namespace Theadventureofhink.features.player.platform.states;

/// <summary>
/// The boomerang's pull upgrade: Hink flies in a straight line to the blade stuck in wood, ending on
/// its foothold. Walls stop him early. Arriving gives the dash back, like grabbing a wall does.
/// </summary>
public class PulledState(PlatformController controller, Vector2 target) : PlayerState("Pulled", controller)
{
    private const float Speed = 260f;
    private const float MaxTime = 1f;
    private float _time;

    public override void Enter()
    {
        Controller.AnimatedSprite.Play("jump");
        Controller.CoyoteTimeFromGroundLeft = 0;
        Controller.CoyoteTimeFromWallLeft = 0;
    }

    public override void Exit()
    {
    }

    public override void PhysicsProcess(double delta, PlayerSkillsState playerSkillsState)
    {
        _time += (float)delta;
        var toTarget = target - Controller.Player.GlobalPosition;
        var step = Speed * (float)delta;
        Controller.Player.Velocity = toTarget.Normalized() * Speed;

        var arrived = toTarget.Length() <= step;
        var collision = Controller.Player.MoveAndCollide(arrived ? toTarget : toTarget.Normalized() * step);
        if (arrived || collision != null || _time >= MaxTime)
        {
            Controller.Player.Velocity = Vector2.Zero;
            Controller.DashesLeft = Controller.NumDashes;
            Controller.ChangeState(new FallingState(Controller));
        }
    }
}
