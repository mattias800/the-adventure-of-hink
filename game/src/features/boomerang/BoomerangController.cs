using Godot;
using System;
using Theadventureofhink.autoloads;
using Theadventureofhink.game_state;

public partial class BoomerangController : Node2D
{
    [Export] public PackedScene BoomerangScene;

    private int _spawnPositionOffset = 8;
    private Vector2 _positionOffsetFromPlayerFeet = new(0, -4);
    private Vector2 _directionWhenPlayerIdle = new(1, 0);

    private Node2D _boomerangInstance;

    /// <summary>Nearer than this to a stuck blade, and above it, throw throws again instead of pulling.</summary>
    private const float PullMinDistance = 24f;

    private GameStateManager _gameStateManager;
    private GameManager _gameManager;

    public override void _Ready()
    {
        _gameStateManager = GetNode<GameStateManager>(Singletons.GameStateManager);
        _gameManager = GetNode<GameManager>(Singletons.GameManager);
        AddToGroup("reset_on_respawn");
    }

    /// <summary>Only with the boomerang emblem, and not while the player is disabled (cutscenes, respawn).</summary>
    private bool CanThrow() =>
        _gameStateManager.GameState.PlayerState.PlayerSkillsState.CanThrowBoomerang.Value &&
        _gameManager.Player is { Enabled: true };

    /// <summary>Removes a boomerang stuck in a wall. Called on respawn.</summary>
    public void ResetState()
    {
        if (_boomerangInstance != null && IsInstanceValid(_boomerangInstance))
        {
            _boomerangInstance.QueueFree();
        }

        _boomerangInstance = null;
    }

    public override void _Process(double delta)
    {
        if (Input.IsActionJustPressed("throw") && CanThrow())
        {
            // With the pull upgrade, throw while the blade is stuck pulls Hink to it. Standing on its
            // foothold or jumping up from it (close and not below it), a throw is a new throw, so
            // footholds still chain up a wall.
            if (IsInstanceValid(_boomerangInstance) &&
                _boomerangInstance is Boomerang { State: Boomerang.BoomerangState.Stuck } stuck &&
                _gameStateManager.GameState.PlayerState.PlayerSkillsState.CanBoomerangPull.Value &&
                WantsPull(stuck.PullTarget - _gameManager.Player.GlobalPosition))
            {
                _gameManager.Player.PlatformController.TriggerPull(stuck.PullTarget);
                return;
            }

            var heldDirection = Input.GetVector("move_left", "move_right", "move_up", "move_down");
            SpawnBoomerang(heldDirection);
        }
    }

    private static bool WantsPull(Vector2 toTarget) => toTarget.Length() > PullMinDistance || toTarget.Y < -2;

    private void SpawnBoomerang(Vector2 heldDirection)
    {
        var direction = heldDirection.Length() > 0.1 ? heldDirection : _directionWhenPlayerIdle;

        if (_boomerangInstance != null && IsInstanceValid(_boomerangInstance))
        {
            if (_boomerangInstance is Boomerang { State: Boomerang.BoomerangState.Stuck })
            {
                _boomerangInstance.QueueFree();
            }
        }

        _boomerangInstance = (Boomerang)BoomerangScene.Instantiate();
        _boomerangInstance.GlobalPosition = GetSpawnGlobalPosition(direction);
        GetTree().Root.AddChild(_boomerangInstance);

        if (_boomerangInstance is Boomerang boomerangInstance)
        {
            boomerangInstance.Throw(direction);
        }
    }

    private void OnPlayerPlayerTurned(string playerDirection)
    {
        if (playerDirection == "left")
        {
            _directionWhenPlayerIdle = new Vector2(-1, 0);
        }
        else
        {
            _directionWhenPlayerIdle = new Vector2(1, 0);
        }
    }

    private Vector2 GetSpawnGlobalPosition(Vector2 direction)
    {
        Vector2 startPosition = GlobalPosition + direction * _spawnPositionOffset;
        return startPosition + _positionOffsetFromPlayerFeet;
    }
}