using Godot;
using Theadventureofhink.autoloads;
using Theadventureofhink.features.player.platform.states;
using Theadventureofhink.game_state;

namespace Theadventureofhink.features.player.platform;

public partial class PlatformController : Node2D
{
    [Export] public CharacterBody2D Player;

    [Export] public WallClimbableProvider WallClimbableProvider;

    [Export] public AnimatedSprite2D AnimatedSprite;

    [Export] public AudioStreamPlayer2D JumpSound;

    [Export] public AudioStreamPlayer2D LandSound;

    [Export] public AudioStreamPlayer2D DashSound;

    [Export] public AudioStreamPlayer2D GrabWallSound;

    [Export] public AudioStreamPlayer2D JumpFromWallSound;

    [Export] public AudioStreamPlayer2D JumpFromAirSound;

    [Export] public RayCast2D WallRayCastLeft;

    [Export] public RayCast2D WallRayCastRight;

    [Export] public PackedScene DustBoomScene;

    public bool Enabled;

    [Signal]
    public delegate void PlayerTurnedEventHandler(string direction);

    [Signal]
    public delegate void PlayerStartedMovingOnGroundEventHandler();

    [Signal]
    public delegate void PlayerStoppedMovingOnGroundEventHandler();

    [Signal]
    public delegate void PlayerDashStartedEventHandler(Vector2 direction);

    [Signal]
    public delegate void PlayerDashStoppedEventHandler();

    public float Speed = 80.0f;
    public float DashSpeed = 400.0f;
    public float DashTime = 0.1f;
    public float MaxFallSpeed = 250.0f;
    public float JumpHorizontalSpeed = 7.0f;
    public float MaxHorizontalSpeed = 80.0f;
    public float JumpVelocity = 150.0f;
    public float JumpReleaseVelocity = 100.0f;
    public float WallGrabTimeLimit = 2.0f;
    public float WallClimbSpeed = 40.0f;
    public float CoyoteTimeLimit = 0.15f;
    public float JumpBufferTime = 0.1f;

    public float Gravity;

    public enum JumpSource
    {
        Ground,
        Wall,
        Air
    }

    public enum PlayerDirection
    {
        Left,
        Right
    }

    public PlayerDirection CurrentPlayerDirection = PlayerDirection.Right;
    public float TimeSinceNoGround;
    public float TimeUntilWallGrabPossible;
    public float WallGrabTimeLeft;
    public float DashTimeLeft;
    public Vector2 DashDirection = Vector2.Zero;
    public float TimeUntilJumpVelocityResetAllowed;
    public float TimeUntilJumpHorizontalControl;
    public int JumpsLeft;
    public int DashesLeft;
    public int NumDoubleJumps = 1;
    public int NumDashes = 1;
    public bool IsAgainstWall = false;
    public float CoyoteTimeFromGroundLeft;
    public float CoyoteTimeFromWallLeft;

    /// <summary>Time left in which a jump pressed in the air, that did nothing, still jumps on landing.</summary>
    public float JumpBufferLeft;
    public Vector2 NormalForLastWallTouched = Vector2.Zero;
    public float VelocityIntoWall;

    private PlayerState _currentState;
    private GameStateManager _gameStateManager;

    /// <summary>Name of the current movement state, e.g. "Idle" or "GrabbingWall". Used by the playtest bot.</summary>
    public string CurrentStateName => _currentState?.Name;

    // Not cached: loading a save slot replaces GameState, and the player outlives that.
    private PlayerSkillsState PlayerSkillsState => _gameStateManager.GameState.PlayerState.PlayerSkillsState;

    public override void _Ready()
    {
        Gravity = (float)ProjectSettings.GetSetting("physics/2d/default_gravity");
        _gameStateManager = GetNode<GameStateManager>(Singletons.GameStateManager);
        ChangeState(new IdleState(this));
    }

    /// <summary>
    /// Wind (px/s) set by the level: it pushes Hink, on the ground and in the air, but not while he holds
    /// on to a wall or is disabled. Walls stop it.
    /// </summary>
    public Vector2 Wind;

    public override void _PhysicsProcess(double delta)
    {
        _currentState?.PhysicsProcess(delta, PlayerSkillsState);
        if (Wind != Vector2.Zero && _currentState is not GrabbingWallState and not DisabledState and not PulledState)
        {
            Player.MoveAndCollide(Wind * (float)delta);
        }

        if (Player.IsOnWall())
        {
            // A coyote wall jump (just after letting go of a wall) pushes away from this wall.
            NormalForLastWallTouched = Player.GetWallNormal();
        }

        UpdatePlayerDirection();
        UpdateTint();
    }

    /// <summary>
    /// A jump pressed in the air is remembered for a moment (<see cref="JumpBufferTime"/>). Called by
    /// the air states before they handle input; a jump that happens clears it again.
    /// </summary>
    public void BufferJump(double delta)
    {
        if (Input.IsActionJustPressed("jump"))
        {
            JumpBufferLeft = JumpBufferTime;
        }
        else if (JumpBufferLeft > 0)
        {
            JumpBufferLeft -= (float)delta;
        }
    }

    /// <summary>A buffered jump fires on landing, as long as jump is still held (so it jumps full height).</summary>
    public bool ConsumeBufferedJump()
    {
        var buffered = JumpBufferLeft > 0 && Input.IsActionPressed("jump");
        JumpBufferLeft = 0;
        return buffered;
    }

    /// <summary>
    /// Shows what Hink has left, like Celeste's hair: a blue tint in the air once the dash is used,
    /// and red flashes when his grip is about to give out.
    /// </summary>
    private void UpdateTint()
    {
        var tint = Colors.White;
        if (Enabled && _currentState is GrabbingWallState && WallGrabTimeLeft < 0.6f)
        {
            if (Mathf.PosMod(Time.GetTicksMsec() / 100, 2) == 0)
            {
                tint = new Color(1f, 0.45f, 0.45f);
            }
        }
        else if (Enabled && PlayerSkillsState.CanDash.Value && DashesLeft <= 0 && !Player.IsOnFloor() &&
                 _currentState is not DashingState)
        {
            tint = new Color(0.55f, 0.7f, 1f);
        }

        AnimatedSprite.Modulate = tint;
    }

    public void ChangeState(PlayerState newState)
    {
        _currentState?.Exit();
        _currentState = newState;
        _currentState.Enter();
    }

    public void UpdatePlayerDirection()
    {
        if (Player.Velocity.X > 0)
        {
            AnimatedSprite.FlipH = false;
            if (CurrentPlayerDirection == PlayerDirection.Left)
            {
                EmitSignal(SignalName.PlayerTurned, "right");
            }

            CurrentPlayerDirection = PlayerDirection.Right;
        }
        else if (Player.Velocity.X < 0)
        {
            AnimatedSprite.FlipH = true;
            if (CurrentPlayerDirection == PlayerDirection.Right)
            {
                EmitSignal(SignalName.PlayerTurned, "left");
            }

            CurrentPlayerDirection = PlayerDirection.Left;
        }
    }

    public void AddVelocityX(float val)
    {
        Player.Velocity = new Vector2(
            Mathf.Clamp(Player.Velocity.X + val, -MaxHorizontalSpeed, MaxHorizontalSpeed),
            Player.Velocity.Y
        );
    }

    public void TriggerJump(JumpSource jumpSource)
    {
        JumpBufferLeft = 0;
        // Any jump ends coyote time. Left running, it gave a free ground jump later in the fall
        // (walk off a ledge, double jump at once, then jump again while falling).
        CoyoteTimeFromGroundLeft = 0;
        CoyoteTimeFromWallLeft = 0;
        switch (jumpSource)
        {
            case JumpSource.Ground:
                JumpSound.Play();
                TimeSinceNoGround = 0.0f;
                TimeUntilWallGrabPossible = 0.1f;
                DashesLeft = NumDashes;
                JumpsLeft = NumDoubleJumps;
                TimeUntilJumpVelocityResetAllowed = 0.0f;
                TimeUntilJumpHorizontalControl = 0.0f;
                break;
            case JumpSource.Air:
                JumpFromAirSound.Play();
                JumpsLeft--;
                TimeUntilJumpVelocityResetAllowed = 0.5f;
                TimeUntilJumpHorizontalControl = 0.1f;
                break;
            case JumpSource.Wall:
                JumpFromWallSound.Play();
                TimeUntilWallGrabPossible = 0.1f;
                DashesLeft = NumDashes;
                JumpsLeft = NumDoubleJumps;
                TimeUntilJumpVelocityResetAllowed = 1.0f;
                TimeUntilJumpHorizontalControl = 0.15f;
                break;
        }

        SpawnDustBoom();
        ChangeState(new JumpingState(this));
        JumpSound.Play();
    }

    public void TriggerDash()
    {
        CoyoteTimeFromGroundLeft = 0;
        CoyoteTimeFromWallLeft = 0;
        // DashingState.Enter sets the direction, plays the sound and uses up the dash.
        ChangeState(new DashingState(this));
    }

    /// <summary>The boomerang's pull upgrade: fly to <paramref name="target"/> (see PulledState).</summary>
    public void TriggerPull(Vector2 target)
    {
        ChangeState(new PulledState(this, target));
    }

    public void TriggerForce(Vector2 force)
    {
        GD.Print("trigger_force");
        GD.Print(force);
        Player.Velocity = force;
        DashesLeft = NumDashes;
        JumpsLeft = NumDoubleJumps;
        TimeSinceNoGround = 0.0f;
        WallGrabTimeLeft = WallGrabTimeLimit;
        TimeUntilJumpVelocityResetAllowed = 5;
        ChangeState(new JumpingState(this));
    }

    public void OnHitJumpSource()
    {
        Player.Velocity = new Vector2(Player.Velocity.X, -JumpVelocity);
        TriggerJump(JumpSource.Ground);
        TimeUntilJumpVelocityResetAllowed = 0.2f;
    }

    public void SpawnDustBoom()
    {
        if (DustBoomScene == null)
        {
            GD.Print("DustBoomScene is null");
            return;
        }

        var dustInstance = DustBoomScene.Instantiate<Node2D>();
        dustInstance.GlobalPosition = Player.GlobalPosition + new Vector2(0, 2);
        Player.GetTree().Root.AddChild(dustInstance);
    }

    public void Enable()
    {
        Enabled = true;
        ChangeState(new IdleState(this));
    }

    public void Disable()
    {
        Enabled = false;
        ChangeState(new DisabledState(this));
    }

    public bool IsNodeIsWallJumpable(Node2D node)
    {
        return WallRayCastRight.GetCollider() is TileMapLayer;
    }

    public Vector2 GetWallJumpDirection(Vector2 wallNormal)
    {
        Vector2 jumpDirection = new Vector2(wallNormal.X, -1);
        return jumpDirection.Normalized();
    }
}