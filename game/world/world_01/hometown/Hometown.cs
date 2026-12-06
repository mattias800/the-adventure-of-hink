using Godot;
using Theadventureofhink.autoloads;
using Theadventureofhink.game_state;
using Theadventureofhink.utils;

public partial class Hometown : Node2D
{
    private Room _room;
    private Room _room2;
    private Room _room1Underground;
    private Room _room2Underground;
    private UndergroundCutscene _undergroundCutscene;
    private HometownVillager _blacksmith;
    private Well _well;

    private MusicManager _musicManager;
    private GameStateManager _gameStateManager;
    private CutsceneManager _cutsceneManager;

    public override void _Ready()
    {
        _musicManager = GetNode<MusicManager>(Singletons.MusicManager);
        _gameStateManager = GetNode<GameStateManager>(Singletons.GameStateManager);
        _cutsceneManager = GetNode<CutsceneManager>(Singletons.CutsceneManager);

        _room = GetNode<Room>("Rooms/Room");
        _room2 = GetNode<Room>("Rooms/Room2");
        _room1Underground = GetNode<Room>("Rooms/Room1Underground");
        _room2Underground = GetNode<Room>("Rooms/Room2Underground");
        _undergroundCutscene = GetNode<UndergroundCutscene>("States/UndergroundCutscene");
        _blacksmith = GetNode<HometownVillager>("States/StartState/Blacksmith");
        _well = GetNode<Well>("Well");

        _well.IsOpen = _gameStateManager.GameState.WorldState.HometownState.WellIsOpen.Value;
        
        if (!_gameStateManager.GameState.PlayerState.PlayerItemsState.GotBlacksmithsHammers.Value)
        {
            _undergroundCutscene.QueueFree();
        }
        else
        {
            _blacksmith.QueueFree();
        }

        _musicManager.PlayTrack(SurfaceTrack);
    }

    /// <summary>
    /// Once the village is under attack, the calm village theme gives way to the attack track. After the
    /// old fort (the attackers are long gone), a quieter one.
    /// </summary>
    private Tracks.Track SurfaceTrack =>
        _gameStateManager.GameState.ChaptersState.IsCompleted("old_fort") ? Tracks.Track.EarlyMorning
        : _gameStateManager.GameState.WorldState.HometownState.WellIsOpen.Value ? Tracks.Track.VillageAttack
        : Tracks.Track.SoftBall;

    /// <summary>
    /// The interlude (game/design/game.md): back home after the old fort, Hink learns that grandpa was
    /// taken. A story stop with no rooms.
    /// </summary>
    public async void OnPlayerEnterScene()
    {
        var chapters = _gameStateManager.GameState.ChaptersState;
        if (chapters.IsCompleted("old_fort") && !chapters.IsCompleted("interlude"))
        {
            var dialogue = GD.Load<Resource>("res://world/chapters/interlude.dialogue");
            await _cutsceneManager.PlayFullDialogue(dialogue, "interlude", 0.8f);
            chapters.Complete("interlude");
            _musicManager.PlayTrack(SurfaceTrack);
        }
    }

    public void OnUndergroundCameraTriggered(Node2D body)
    {
        if (CollisionUtil.IsPlayer(body))
        {
            _room.Enabled = false;
            _room2.Enabled = false;
            _room1Underground.Enabled = true;
            _room2Underground.Enabled = true;
            _musicManager.PlayTrack(Tracks.Track.Underground);
        }
    }

    public void OnOvergroundCameraTriggered(Node2D body)
    {
        if (CollisionUtil.IsPlayer(body))
        {
            _room.Enabled = true;
            _room2.Enabled = true;
            _room1Underground.Enabled = false;
            _room2Underground.Enabled = false;
            _musicManager.PlayTrack(SurfaceTrack);
        }
    }
}