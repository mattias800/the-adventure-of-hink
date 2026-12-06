using Godot;
using Theadventureofhink.autoloads;
using Theadventureofhink.entities.portals;
using Theadventureofhink.game_state;
using Theadventureofhink.world;

public partial class BlockingPortal : StaticBody2D, IPortal
{
    [Export] public bool Enabled = true;

    [Export] public Stage NextStage;

    [Export] public string TargetPortalName;

    /// <summary>
    /// Chapters that must be done before this portal shows up on the map, comma separated (ids from
    /// ChaptersState, such as "old_fort,interlude"). Empty: always there.
    /// </summary>
    [Export] public string Requires = "";

    private GameManager _gameManager;
    private ContextBubble _contextBubble;

    private bool _playerIsTouching;

    public override void _Ready()
    {
        _gameManager = GetNode<GameManager>(Singletons.GameManager);
        _contextBubble = GetNode<ContextBubble>("ContextBubble");
        _contextBubble.Scale = Vector2.Zero;
        _contextBubble.SetLabel(Stages.GetStateInfo(NextStage).MapLabel);

        if (!RequirementsMet())
        {
            // Not yet on the map: hidden, not solid, not touchable.
            Visible = false;
            CollisionLayer = 0;
            ProcessMode = ProcessModeEnum.Disabled;
        }
    }

    private bool RequirementsMet()
    {
        var state = GetNode<GameStateManager>(Singletons.GameStateManager).GameState;
        foreach (var id in Requires.Split(',', System.StringSplitOptions.RemoveEmptyEntries | System.StringSplitOptions.TrimEntries))
        {
            var done = id == "broken_bridge"
                ? state.WorldState.BrokenBridgeState.HasReachedFort.Value || state.ChaptersState.IsCompleted(id)
                : state.ChaptersState.IsCompleted(id);
            if (!done)
            {
                return false;
            }
        }

        return true;
    }

    public override void _Process(double delta)
    {
        var targetSize = _playerIsTouching ? Vector2.One : Vector2.Zero;

        _contextBubble.Scale = _contextBubble.Scale.Lerp(targetSize, (float)delta * 20);

        if (_playerIsTouching)
        {
            if (Input.IsActionPressed("interact"))
            {
                _gameManager.OnPlayerEnteredPortal(this);
            }
        }
    }

    public Stage GetNextStage()
    {
        return NextStage;
    }

    public string GetTargetPortalName()
    {
        return TargetPortalName;
    }

    public new string GetName()
    {
        return Name;
    }

    public void OnPlayerStartTouching()
    {
        _playerIsTouching = true;
    }

    public void OnPlayerStopTouching()
    {
        _playerIsTouching = false;
    }

    /// The node origin is where the label bubble sits (above the portal), so the
    /// player spawns at the SpawnPoint marker instead, outside the solid body.
    public Vector2 GetSpawnPosition()
    {
        return GetNodeOrNull<Marker2D>("SpawnPoint")?.GlobalPosition ?? GlobalPosition;
    }
}