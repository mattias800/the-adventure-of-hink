using Godot;
using System;
using System.Linq;
using Theadventureofhink.autoloads;
using Theadventureofhink.game_state;
using Theadventureofhink.game_state.world;
using Theadventureofhink.utils;

public partial class Underground01 : Node2D
{
	private GameStateManager _gameStateManager;
	private CutsceneManager _cutsceneManager;
	private Detonator _detonator;
	private Bomb _bomb;
	private TileMapLayer _bombBlockGround;

	private HometownUndergroundState State => _gameStateManager.GameState.WorldState.HometownUndergroundState;

	public override void _Ready()
	{
		_gameStateManager = GetNode<GameStateManager>(Singletons.GameStateManager);
		_cutsceneManager = GetNode<CutsceneManager>(Singletons.CutsceneManager);
		_detonator = GetNode<Detonator>("BombLogic/Detonator");
		_bomb = GetNode<Bomb>("BombLogic/Bomb");
		_bombBlockGround = GetNode<TileMapLayer>("BombBlockGround");

		GetNode<MusicManager>(Singletons.MusicManager).PlayTrack(Tracks.Track.Underground);

		// Prevent player from getting stuck, if this was reached too early for some reason.
		_gameStateManager.GameState.PlayerState.PlayerSkillsState.CanDoubleJump.SetValue(true);
		_gameStateManager.GameState.PlayerState.PlayerSkillsState.CanWallJump.SetValue(true);
		_gameStateManager.GameState.PlayerState.PlayerSkillsState.CanClimbWalls.SetValue(true);

		// Once blown up, the way stays open.
		if (State.BombExploded.Value)
		{
			_bombBlockGround.QueueFree();
			_bomb.QueueFree();
			_detonator.SetDone();
		}
	}

	public async void OnPlayerEnteredBombHint(Node2D body)
	{
		if (!CollisionUtil.IsPlayer(body) || State.BombExploded.Value || !GameStateManager.Once(State.HasSeenBomb))
		{
			return;
		}

		_cutsceneManager.StartDialogue();
		// The bomb is low on screen: show the dialogue at the top, so it stays visible.
		DialogueManagerRuntime.DialogueBalloon.ShowAtTop = true;
		await Hink("Huh? Is that a bomb down there?");
		await Hink("What is a bomb doing down here..?");
		await Hink("And this box has a plunger, wired to it.");
		await Hink("If I push it, maybe the blast clears that wall out of my way.");
		await Hink("I'm safe up here, at least. I hope.");
		DialogueManagerRuntime.DialogueBalloon.ShowAtTop = false;
		_cutsceneManager.EndDialogue();
	}

	public void OnPlayerInteractWithBomb()
	{
		_detonator.Arm();
	}

	public async void OnBombExplode()
	{
		var smokes = GetTree().GetNodesInGroup("bomb_smokes").OfType<CpuParticles2D>();
		foreach (var s in smokes)
		{
			s.Emitting = true;
		}
		_bombBlockGround.QueueFree();
		State.BombExploded.SetValue(true);

		await ToSignal(GetTree().CreateTimer(1.5), Timer.SignalName.Timeout);
		await _cutsceneManager.PlaySingleCharacterLine("Hink", "Whoa! That did it. The way is open!");
	}

	private System.Threading.Tasks.Task Hink(string say) => _cutsceneManager.PlayDialogueCharacterLine("Hink", say);
}
