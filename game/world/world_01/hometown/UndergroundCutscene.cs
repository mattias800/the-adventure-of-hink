using Godot;
using System;
using System.Linq;
using System.Threading.Tasks;
using Theadventureofhink.autoloads;
using Theadventureofhink.entities.fire;
using Theadventureofhink.game_state;
using Theadventureofhink.utils;
using Theadventureofhink.world.world_01.hometown.fireplace;

public partial class UndergroundCutscene : Node2D
{
    private Resource _resource = ResourceLoader.Load("res://world/characters/hometown/hometown_villager.dialogue");

    private GameStateManager _gameStateManager;
    private GameManager _gameManager;
    private CutsceneManager _cutsceneManager;
    private Checkpoint _checkpointLeftOfFire;
    private Checkpoint _checkpointByWell;
    private Fireplace _fireplace;
    private Node2D _fireArrow;
    private Node2D _fireArrow2;
    private Node2D _fireArrow3;
    private Well _well;
    private MusicManager _musicManager;
    private Interactible _blacksmith;
    private AnimatedSprite2D _blacksmithSprite;

    public override void _Ready()
    {
        _gameStateManager = GetNode<GameStateManager>(Singletons.GameStateManager);
        _gameManager = GetNode<GameManager>(Singletons.GameManager);
        _cutsceneManager = GetNode<CutsceneManager>(Singletons.CutsceneManager);
        _musicManager = GetNode<MusicManager>(Singletons.MusicManager);
        _checkpointLeftOfFire = GetNode<Checkpoint>("../../Checkpoints/Checkpoint");
        _checkpointByWell = GetNode<Checkpoint>("../../Checkpoints/Checkpoint4");
        _fireplace = GetNode<Fireplace>("Fireplace");
        _fireArrow = GetNode<Node2D>("FireArrow");
        _fireArrow2 = GetNode<Node2D>("FireArrow2");
        _fireArrow3 = GetNode<Node2D>("FireArrow3");
        _well = GetNode<Well>("../../Well");
        _blacksmith = GetNode<Interactible>("BlacksmithCutscene");
        _blacksmithSprite = GetNode<AnimatedSprite2D>("BlacksmithCutscene/AnimatedSprite2D");

        _fireplace.Visible = false;
        _fireArrow.Visible = false;
        _fireArrow2.Visible = false;
        _fireArrow3.Visible = false;

        SetAllEnemiesVisible(false);

        if (_gameStateManager.GameState.WorldState.HometownState.WellIsOpen.Value && !AttackIsOver)
        {
            RestoreAttack();
        }
    }

    /// <summary>Once Hink is back from the old fort, the attackers are long gone and the fires are out.</summary>
    private bool AttackIsOver => _gameStateManager.GameState.ChaptersState.IsCompleted("old_fort");

    /// <summary>
    /// Hometown loaded with the attack already underway (from a save by the well): the fire still
    /// blocks the way left, the arrows are where they hit, and the blacksmith urges Hink on.
    /// </summary>
    private void RestoreAttack()
    {
        _fireplace.Visible = true;
        _fireplace.StartFire();
        _fireArrow.Visible = true;
        _fireArrow2.Visible = true;
        _fireArrow3.Visible = true;
        _checkpointLeftOfFire.Monitoring = false;
    }

    /// <summary>Talking to the blacksmith: the cutscene the first time, a reminder after that.</summary>
    public async void OnBlacksmithInteracted()
    {
        if (AttackIsOver)
        {
            await _cutsceneManager.PlayDialogueCharacterLine("Blacksmith", "Go on, Hink. Bring him home. We'll manage here.");
            _blacksmith.Activate();
            return;
        }

        if (_gameStateManager.GameState.WorldState.HometownState.WellIsOpen.Value)
        {
            await _cutsceneManager.PlayFullDialogue(_resource, "blacksmith_attack");
            _blacksmith.Activate();
            return;
        }

        StartCutscene();
    }


    private Task Blacksmith(string say) => _cutsceneManager.PlayDialogueCharacterLine("Blacksmith", say);
    private Task Hink(string say) => _cutsceneManager.PlayDialogueCharacterLine("Hink", say);

    public async void StartCutscene()
    {
        _cutsceneManager.StartDialogue();

        await Blacksmith("Oh, you got my hammer?");
        await Hink("Yes, here you go!");
        await Blacksmith(
            "Thanks! Hold on, I'm gonna build the coolest thing!");
        await Hink(".. OK.");
        _blacksmithSprite.Play("working");
        await ToSignal(GetTree().CreateTimer(2.0), "timeout");

        await _cutsceneManager.TransitionOut();
        _fireplace.Visible = true;
        _blacksmithSprite.Play("idle");
        await ToSignal(GetTree().CreateTimer(1.0), "timeout");
        _cutsceneManager.TransitionIn();
        await ToSignal(GetTree().CreateTimer(1.0), "timeout");

        await Blacksmith("Tada!");
        await Hink("Wha... is that a fireplace?");
        await Blacksmith("Yeah! Sweet, huh?");
        await Hink("Yes. But... it is outdoors..?");
        await Blacksmith("Yeah! Sweet, huh? Huh? Huh?");
        await Hink("Why not build it indoors?");
        await Blacksmith(
            "Oh, I see. Somebody doesn't wanna enjoy this sweet, cozy fireplace!");
        await Blacksmith(
            "I get it, everybody enjoy it, except for Hink!");
        await Hink("...");
        await Blacksmith("You suck!");
        await Hink("Sorry.");
        // The calm village music cuts out at the scream; the attack track starts as the arrows hit.
        _musicManager.Stop();
        await _cutsceneManager.PlayDialogueCharacterLine("Woman", "Someone is attacking the village!!");

        await Blacksmith("Huh? What are you talking about?");
        await ShootFireArrows();
        _fireplace.StartFire();
        _musicManager.PlayTrack(Tracks.Track.VillageAttack);
        await ToSignal(GetTree().CreateTimer(1.0), "timeout");
        await Blacksmith("Holy shit! What the hell!");
        await Blacksmith("Hink, hurry! We need to get to safety!");
        await Blacksmith("I have opened the well, get in it, fast!");
        await Hink("But, what about you guys?");
        await Blacksmith("No time for that Hink, get down the well NOW!");
        _cutsceneManager.EndDialogue();
        
        _well.IsOpen = true;
        _gameStateManager.GameState.WorldState.HometownState.WellIsOpen.SetValue(true);

        // The fire now blocks the way left, so respawn on the well's side of it.
        _checkpointLeftOfFire.SetDeferred(Area2D.PropertyName.Monitoring, false);
        _gameManager.SetCurrentCheckpointAndSave(_checkpointByWell);

        // He can be talked to again, to tell Hink to hurry.
        _blacksmith.Activate();
    }

    public async Task ShootFireArrows()
    {
        var arrow1end = _fireArrow.GlobalPosition;
        _fireArrow.GlobalPosition = arrow1end - new Vector2(320, 0);
        _fireArrow.Visible = true;
        var arrow2end = _fireArrow2.GlobalPosition;
        _fireArrow2.GlobalPosition = arrow2end - new Vector2(320, 0);
        _fireArrow2.Visible = true;
        var arrow3end = _fireArrow3.GlobalPosition;
        _fireArrow3.GlobalPosition = arrow3end - new Vector2(320, 0);
        _fireArrow3.Visible = true;

        var tween = CreateTween();
        tween.TweenProperty(_fireArrow, "global_position", arrow1end, 1.0f);
        await ToSignal(tween, "finished");

        var tween2 = CreateTween();
        tween2.TweenProperty(_fireArrow2, "global_position", arrow2end, 1.0f);
        await ToSignal(GetTree().CreateTimer(0.3), "timeout");
        var tween3 = CreateTween();
        tween3.TweenProperty(_fireArrow3, "global_position", arrow3end, 1.0f);
        await ToSignal(tween3, "finished");
    }

    public void OnBodyEnteredFireTrigger(Node2D body)
    {
        if (CollisionUtil.IsPlayer(body))
        {
            var fires = GetTree().GetNodesInGroup("fires").OfType<HouseFire>();

            foreach (var fire in fires)
            {
                fire.State = FireState.OnFire;
            }

            SetAllEnemiesVisible(true);
        }
    }

    public void SetAllEnemiesVisible(bool visible)
    {
        var list = GetTree().GetNodesInGroup("enemies").OfType<Node2D>();
        foreach (var e in list)
        {
            e.Visible = visible;
        }
    }
}