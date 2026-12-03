using Godot;
using System.Threading.Tasks;
using Theadventureofhink.autoloads;
using Theadventureofhink.game_state;
using Theadventureofhink.game_state.world;
using Theadventureofhink.utils;

/// <summary>
/// The broken bridge: the attackers burned the bridge over the river. Hink climbs down into the
/// gorge, crosses the river and climbs the far cliff to the old fort. See game/design/act_2.md.
/// </summary>
public partial class BrokenBridge : Node2D
{
    private GameStateManager _gameStateManager;
    private CutsceneManager _cutsceneManager;
    private GameManager _gameManager;

    private BrokenBridgeState State => _gameStateManager.GameState.WorldState.BrokenBridgeState;

    public override void _Ready()
    {
        _gameStateManager = GetNode<GameStateManager>(Singletons.GameStateManager);
        _cutsceneManager = GetNode<CutsceneManager>(Singletons.CutsceneManager);
        _gameManager = GetNode<GameManager>(Singletons.GameManager);

        // The dash comes from the underground, which leads here. Make sure it can't be missing.
        _gameStateManager.GameState.PlayerState.PlayerSkillsState.CanDash.SetValue(true);

        GetNode<MusicManager>(Singletons.MusicManager).PlayTrack(Tracks.Track.HinkTheGame);
    }

    public async void OnPlayerEnterScene()
    {
        // Arriving from the north bank for the first time.
        if (_gameManager.Player.GlobalPosition.X < 200 && GameStateManager.Once(State.HasSeenBrokenBridge))
        {
            _cutsceneManager.StartDialogue();
            await Wait(1.0);
            await Hink("The bridge! They burned it down...");
            await Hink("It's much too far to jump, even with the dash.");
            await Hink("I'll have to climb down to the river and cross it.");
            await Hink("The fort is up on the other side. I just have to get there!");
            _cutsceneManager.EndDialogue();
        }
    }

    public async void OnPlayerReachedFort(Node2D body)
    {
        if (!CollisionUtil.IsPlayer(body) || !GameStateManager.Once(State.HasReachedFort))
        {
            return;
        }

        _cutsceneManager.StartDialogue();
        await Hink("The fort! I made it.");
        await Hink("Hello? Is anyone there? We need help!");
        await Wait(1.5);
        await Hink("...");
        await Hink("No answer. The gate is shut, and it's all quiet.");
        await Hink("Where did all the soldiers go?");
        await Hink("There has to be another way in. I'm not giving up.");
        _cutsceneManager.EndDialogue();
    }

    private Task Hink(string say) => _cutsceneManager.PlayDialogueCharacterLine("Hink", say);

    private async Task Wait(double seconds) => await ToSignal(GetTree().CreateTimer(seconds), Timer.SignalName.Timeout);
}
