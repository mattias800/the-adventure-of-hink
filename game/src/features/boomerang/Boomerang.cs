using Godot;
using System.Linq;
using Theadventureofhink.autoloads;
using Theadventureofhink.utils;

/// <summary>
/// The saw blade boomerang (an emblem, found in the old fort). It flies out and comes back. It sticks
/// in wood (bodies in group "wood"), where it becomes a small foothold Hink can stand on; from other
/// walls it bounces back. It lights switches it flies through (see TouchSwitch).
/// </summary>
public partial class Boomerang : Node2D
{
    [Signal]
    public delegate void CollidedWithPlayerEventHandler();

    [Signal]
    public delegate void HitBodyEventHandler(Node2D body);

    public BoomerangState State = BoomerangState.GoingOut;

    // Enum for State
    public enum BoomerangState
    {
        GoingOut,
        GoingBack,
        Stuck
    }

    // Nodes
    private Area2D _area2d;
    private Sprite2D _sprite2d;
    private AudioStreamPlayer2D _startSound;
    private AudioStreamPlayer2D _stuckSound;
    private AudioStreamPlayer2D _flyingSound;

    // Movement
    private Vector2 _currentVelocity = new Vector2(1, 0);
    private float _maxSpeed = 200.0f;

    private float _outgoingProgress = 0.0f;
    private float _outgoingThreshold = 0.2f;
    private float _angularVelocityMultiplier = 0.07f;

    // Visual
    private float _rotationSpeed = 4.0f;
    private bool _rotating = true;

    // Singletons
    private GameManager _gameManager;

    /// <summary>After bouncing off a wall, other walls are ignored for a moment so it can fly free.</summary>
    private float _ignoreWallsTime;

    private Node _scene;

    public override void _Ready()
    {
        _gameManager = GetNode<GameManager>(Singletons.GameManager);

        // Initialize onready variables
        _area2d = GetNode<Area2D>("Area2D");
        _sprite2d = GetNode<Sprite2D>("Sprite2D");
        _startSound = GetNode<AudioStreamPlayer2D>("StartSound");
        _stuckSound = GetNode<AudioStreamPlayer2D>("StuckSound");
        _flyingSound = GetNode<AudioStreamPlayer2D>("FlyingSound");
        AddToGroup("boomerang");
        _scene = GetTree().CurrentScene;
    }

    private static bool IsWood(Node2D body) => body.IsInGroup("wood");

    /// <summary>
    /// What it hit, if anything: wood makes it stick, other walls make it bounce back (on the way out)
    /// or drop (on the way back).
    /// </summary>
    private bool HandleHit(System.Collections.Generic.IEnumerable<Node2D> bodies)
    {
        var list = CollisionUtil.BodiesExceptPlayer(new Godot.Collections.Array<Node2D>(bodies)).ToList();
        if (list.Count == 0)
        {
            return false;
        }

        var wood = list.FirstOrDefault(IsWood);
        if (wood != null)
        {
            EmitSignal(SignalName.HitBody, wood);
            EnterState(BoomerangState.Stuck);
            return true;
        }

        if (_ignoreWallsTime > 0)
        {
            return false;
        }

        EmitSignal(SignalName.HitBody, list[0]);
        _stuckSound.Play();
        if (State == BoomerangState.GoingOut)
        {
            _currentVelocity = -_currentVelocity;
            _ignoreWallsTime = 0.15f;
            EnterState(BoomerangState.GoingBack);
        }
        else
        {
            QueueFree();
        }

        return true;
    }

    public void Throw(Vector2 direction)
    {
        _currentVelocity = direction;
        _outgoingProgress = 0.0f;
        EnterState(BoomerangState.GoingOut);
    }

    public override void _Process(double delta)
    {
        switch (State)
        {
            case BoomerangState.GoingOut:
                _sprite2d.Rotate(Mathf.Pi * _rotationSpeed * (float)delta);
                break;

            case BoomerangState.GoingBack:
                _sprite2d.Rotate(Mathf.Pi * _rotationSpeed * (float)delta);
                GlobalRotation = 0.0f;
                break;

            case BoomerangState.Stuck:
                // Do nothing
                break;
        }
    }

    public override void _PhysicsProcess(double delta)
    {
        // Left behind when the level changes: it was added to the root, not the level.
        if (GetTree().CurrentScene != _scene)
        {
            QueueFree();
            return;
        }

        _ignoreWallsTime -= (float)delta;
        switch (State)
        {
            case BoomerangState.GoingOut:
                if (HandleHit(_area2d.GetOverlappingBodies()))
                {
                    return;
                }

                _outgoingProgress += (float)delta;
                GlobalPosition += _currentVelocity * _maxSpeed * (float)delta;

                if (_outgoingProgress >= _outgoingThreshold)
                {
                    EnterState(BoomerangState.GoingBack);
                }

                break;

            case BoomerangState.GoingBack:
                var bodiesBack = _area2d.GetOverlappingBodies();

                if (CollisionUtil.BodiesContainPlayer(bodiesBack))
                {
                    EmitSignal(SignalName.CollidedWithPlayer);
                    QueueFree();
                    return;
                }

                if (HandleHit(bodiesBack))
                {
                    return;
                }

                var directionToPlayer = _gameManager.Player.GlobalPosition - GlobalPosition;
                _currentVelocity += directionToPlayer.Normalized() * _angularVelocityMultiplier;

                if (_currentVelocity.Length() > 1.0f)
                {
                    _currentVelocity = _currentVelocity.Normalized();
                }

                GlobalPosition += _currentVelocity * _maxSpeed * (float)delta;
                break;

            case BoomerangState.Stuck:
                // Do nothing
                break;
        }
    }

    private void EnterState(BoomerangState next)
    {
        State = next;
        GD.Print("Boomerang EnterState: " + State);
        switch (State)
        {
            case BoomerangState.GoingOut:
                _startSound.Play(0.05f);
                _flyingSound.Play();
                break;

            case BoomerangState.GoingBack:
                // Do nothing
                break;

            case BoomerangState.Stuck:
                _stuckSound.Play();
                _flyingSound.Stop();
                _sprite2d.Rotation = 0.0f;
                AddFoothold();
                break;
        }
    }

    /// <summary>
    /// Where Hink's centre is when he stands on the foothold: the pull upgrade pulls him there.
    /// (Hink is 8×8 around his origin; the foothold's top is 3 px above the blade.)
    /// </summary>
    public Vector2 PullTarget => GlobalPosition + _footholdOffset + new Vector2(0, -7);

    private Vector2 _footholdOffset;

    /// <summary>Stuck in wood, the blade is a small one-way ledge Hink can stand on.</summary>
    private void AddFoothold()
    {
        // The blade is half in the wood: the ledge sticks out on Hink's side, so he can land on it.
        var outward = -new Vector2(Mathf.Sign(_currentVelocity.X), 0) * 5;
        _footholdOffset = outward;
        var body = new StaticBody2D { Position = outward };
        body.AddChild(new CollisionShape2D
        {
            Shape = new RectangleShape2D { Size = new Vector2(12, 3) },
            Position = new Vector2(0, -1.5f),
            OneWayCollision = true
        });
        AddChild(body);
    }
}
