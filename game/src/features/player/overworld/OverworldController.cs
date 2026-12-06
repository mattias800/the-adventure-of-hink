using Godot;
using System;
using System.Collections.Generic;
using Theadventureofhink.features.world_map;

/// <summary>
/// Hink on the world map. On a path map (a <see cref="PathMap"/> in the scene) he moves along the roads
/// from stop to stop: press a direction at a stop to go, the opposite direction to turn back. Without
/// one, he walks freely.
/// </summary>
public partial class OverworldController : Node2D
{
    [Export]
    public CharacterBody2D Player;
    
    [Export]
    public AnimatedSprite2D AnimatedSprite;

    public bool Enabled;
    
    // Enums
    public enum State
    {
        Disabled,
        Idle
    }

    public enum PlayerDirection
    {
        Left,
        Right
    }

    // Constants
    private float _speed = 50.0f;
    private const float PathSpeed = 90.0f;

    // On a path map: the road being walked, and the index of the point Hink walks towards.
    private PathMap _pathMap;
    private List<Vector2> _route;
    private int _routeIndex;
    // Hink stops at every place: the direction must be let go before he walks on (not at junctions).
    private bool _waitForRelease;

    /// <summary>True while Hink walks a road between two stops on the path map.</summary>
    public bool IsWalkingPath => _route != null;

    // Variables
    private State _state = State.Idle;
    private PlayerDirection _playerDirection = PlayerDirection.Right;
    
    public override void _PhysicsProcess(double delta)
    {
        if (!Enabled)
        {
            return;
        }
        
        var direction = Input.GetVector("move_left", "move_right", "move_up", "move_down");

        if (_pathMap == null || !IsInstanceValid(_pathMap))
        {
            _pathMap = GetTree().GetFirstNodeInGroup("path_map") as PathMap;
            _route = null;
        }

        if (_pathMap != null)
        {
            if (_state == State.Idle)
            {
                WalkPath(direction, (float)delta);
            }

            return;
        }

        switch (_state)
        {
            case State.Disabled:
                break;

            case State.Idle:
                if (direction.Length() > 0.0)
                {
                    AnimatedSprite.Play("walk");
                }
                else
                {
                    AnimatedSprite.Play("idle");
                }

                if (direction.Length() > 0.0)
                {
                    Player.Velocity = Player.Velocity.Lerp(direction * _speed, 0.3f);
                }
                else
                {
                    // Slide when stopping
                    Player.Velocity = new Vector2(
                        Mathf.MoveToward(Player.Velocity.X, 0, _speed),
                        Mathf.MoveToward(Player.Velocity.Y, 0, _speed)
                    );
                }

                Player.MoveAndSlide();
                break;
        }

        if (Player.Velocity.X > 0)
        {
            AnimatedSprite.FlipH = false;
            if (_playerDirection == PlayerDirection.Left)
            {
                // Emit signal: player_turned("right")
            }
            _playerDirection = PlayerDirection.Right;
        }
        else if (Player.Velocity.X < 0)
        {
            AnimatedSprite.FlipH = true;
            if (_playerDirection == PlayerDirection.Right)
            {
                // Emit signal: player_turned("left")
            }
            _playerDirection = PlayerDirection.Left;
        }
    }

    private void WalkPath(Vector2 input, float delta)
    {
        // Only the stronger axis of the stick counts: roads go up, down, left and right.
        var press = Mathf.Abs(input.X) >= Mathf.Abs(input.Y)
            ? new Vector2(Mathf.Sign(input.X), 0)
            : new Vector2(0, Mathf.Sign(input.Y));
        if (input.Length() < 0.5f)
        {
            press = Vector2.Zero;
        }

        if (press == Vector2.Zero)
        {
            _waitForRelease = false;
        }

        if (_route == null && press != Vector2.Zero && !_waitForRelease)
        {
            _route = _pathMap.RouteFrom(Player.GlobalPosition, press);
            _routeIndex = 1;
        }
        else if (_route != null && press != Vector2.Zero)
        {
            // Turn back: walk the way he came, to the stop he left.
            var heading = (_route[_routeIndex] - Player.GlobalPosition).Normalized();
            if (heading.Dot(press) < -0.7f)
            {
                var back = new List<Vector2> { Player.GlobalPosition };
                for (var i = _routeIndex - 1; i >= 0; i--)
                {
                    back.Add(_route[i]);
                }

                _route = back;
                _routeIndex = 1;
            }
        }

        if (_route == null)
        {
            Player.Velocity = Vector2.Zero;
            AnimatedSprite.Play("idle");
            return;
        }

        var step = PathSpeed * delta;
        var position = Player.GlobalPosition;
        while (step > 0 && _route != null)
        {
            var target = _route[_routeIndex];
            var distance = position.DistanceTo(target);
            if (distance > step)
            {
                position += (target - position) / distance * step;
                step = 0;
            }
            else
            {
                position = target;
                step -= distance;
                _routeIndex++;
                if (_routeIndex >= _route.Count)
                {
                    _route = null;
                    _waitForRelease = _pathMap.IsPlace(position);
                }
            }
        }

        Player.Velocity = (position - Player.GlobalPosition) / delta;
        Player.GlobalPosition = position;
        AnimatedSprite.Play(_route != null ? "walk" : "idle");
        if (Mathf.Abs(Player.Velocity.X) > 1)
        {
            AnimatedSprite.FlipH = Player.Velocity.X < 0;
        }
    }

    public void EnterState(State nextState)
    {
        GD.Print("Enter state: " + StateToString(nextState));
        switch (nextState)
        {
            case State.Disabled:
                AnimatedSprite.Play("idle");
                break;

            case State.Idle:
                AnimatedSprite.Play("idle");
                break;
        }
        _state = nextState;
    }

    public string StateToString(State s)
    {
        switch (s)
        {
            case State.Idle:
                return "IDLE";
            case State.Disabled:
                return "DISABLED";
            default:
                return "";
        }
    }

    public void Enable()
    {
        Enabled = true;
        EnterState(State.Idle);
    }

    public void Disable()
    {
        Enabled = false;
        EnterState(State.Disabled);
    }
}