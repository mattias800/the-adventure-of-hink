using Godot;
using System.Threading.Tasks;
using Theadventureofhink.autoloads;
using Theadventureofhink.game_state;
using Theadventureofhink.features.world_map;

public partial class Overworld01 : Node2D
{
    private Resource resource = ResourceLoader.Load("res://world/overworld_01/overworld_01.dialogue");

    private MusicManager _musicManager;
    private GameStateManager _gameStateManager;
    private CutsceneManager _cutsceneManager;
    private CameraManager _cameraManager;
    private GameManager _gameManager;
    private Node2D _villageSmoke;
    private Node2D _digSiteSmoke;
    private Node2D _villageView;

    private bool VillageWasAttacked => _gameStateManager.GameState.WorldState.HometownState.WellIsOpen.Value;

    // The burnt village smoulders until Hink comes home (the interlude). Seen from the fort's gate across
    // the river, the smoke leads him back.
    private bool VillageIsSmoking => VillageWasAttacked && !_gameStateManager.GameState.ChaptersState.IsCompleted("interlude");

    public override void _Ready()
    {
        _musicManager = GetNode<MusicManager>(Singletons.MusicManager);
        _cutsceneManager = GetNode<CutsceneManager>(Singletons.CutsceneManager);
        _gameStateManager = GetNode<GameStateManager>(Singletons.GameStateManager);
        _cameraManager = GetNode<CameraManager>(Singletons.CameraManager);
        _gameManager = GetNode<GameManager>(Singletons.GameManager);
        _villageSmoke = GetNode<Node2D>("WorldMap/VillageSmoke");
        _digSiteSmoke = GetNode<Node2D>("WorldMap/DigSiteSmoke");
        _villageView = GetNode<Node2D>("WorldMap/VillageView");

        // Once the village has been attacked, smoke rises from it, and it stays burnt until the end.
        _villageSmoke.Visible = VillageIsSmoking;
        var burnt = VillageWasAttacked && !_gameStateManager.GameState.ChaptersState.IsCompleted("inside_the_mountain");
        GetNode<CanvasItem>("WorldMap/Village").Visible = !burnt;
        GetNode<CanvasItem>("WorldMap/VillageBurnt").Visible = burnt;

        // Hink sees smoke over the mountains from the old fort's lookout: it shows on the map from then
        // on, above the dig site, until he has been there. It leads him on (world/overworld_01/README.md).
        var chapters = _gameStateManager.GameState.ChaptersState;
        _digSiteSmoke.Visible = chapters.IsCompleted("old_fort") && !chapters.IsCompleted("dig_site");

        _musicManager.PlayTrack(Tracks.Track.WhisperingShadows);
    }

    public async void OnPlayerEnterScene()
    {
        var state = _gameStateManager.GameState.WorldState.Overworld01State;

        if (VillageIsSmoking && GameStateManager.Once(state.HasSeenVillageSmoke))
        {
            state.HasEverVisited.SetValue(true);
            await PlayVillageSmokeCutscene();
        }
        else if (GameStateManager.Once(state.HasEverVisited))
        {
            await _cutsceneManager.PlayFullDialogue(resource, "first_entry", 1.0f);
        }

        // Roads that opened since Hink was last here are drawn in front of him: the way on.
        var paths = GetNode<PathMap>("WorldMap/Paths");
        if (paths.HasNewPaths)
        {
            _cutsceneManager.StartDialogue();
            await Wait(0.8);
            await paths.RevealNewPaths(_gameManager.Player);
            _cutsceneManager.EndDialogue();
        }
    }

    /// <summary>
    /// The first time on the world map after escaping through the windmill: Hink looks back at the
    /// burning village and decides where to go for help.
    /// </summary>
    private async Task PlayVillageSmokeCutscene()
    {
        _cutsceneManager.StartDialogue();
        await Wait(1.0);
        await Hink("Phew... I made it out.");
        await Hink("So the tunnel comes out under the old windmill.");

        await _cameraManager.PanTo(_villageView, 3.5);
        await Wait(1.0);
        await Hink("...");
        await Hink("The village... it's burning.");
        await Hink("Grandpa, everyone... I hope they're hiding somewhere safe.");

        await _cameraManager.PanTo(_gameManager.Player, 2.5);
        await Wait(0.5);
        await Hink("I can't fight them on my own.");
        await Hink("The old fort, south across the river! There are soldiers there.");
        await Hink("They have to help us!");
        _cutsceneManager.EndDialogue();
    }

    private Task Hink(string say) => _cutsceneManager.PlayDialogueCharacterLine("Hink", say);

    private async Task Wait(double seconds) => await ToSignal(GetTree().CreateTimer(seconds), Timer.SignalName.Timeout);
}
