using Godot;
using Theadventureofhink.autoloads;

namespace Theadventureofhink.entities.challenge;

/// <summary>
/// A switch that lights up when Hink touches it, or the boomerang flies through it. When every switch under the same parent node is lit,
/// the <see cref="SwitchGate"/>s there open. Until then, dying turns the switches off again.
/// Drawn in code.
/// </summary>
public partial class TouchSwitch : Node2D
{
    private static readonly Color Off = new(0.55f, 0.5f, 0.35f);
    private static readonly Color On = new(1f, 0.85f, 0.3f);

    private GameManager _gameManager;
    private Area2D _area;
    private AudioStreamPlayer2D _sound;
    private float _time;

    public bool Lit { get; private set; }

    /// <summary>Set when the gate has opened: the switch then stays lit.</summary>
    public bool Locked;

    public override void _Ready()
    {
        _gameManager = GetNode<GameManager>(Singletons.GameManager);
        AddToGroup("reset_on_respawn");
        AddToGroup("search_state");

        // Layer 0: the player's squish rays collide with areas.
        _area = new Area2D { CollisionLayer = 0, CollisionMask = 1, Monitorable = false };
        _area.AddChild(new CollisionShape2D { Shape = new CircleShape2D { Radius = 6 } });
        AddChild(_area);

        _sound = new AudioStreamPlayer2D
        {
            Stream = GD.Load<AudioStream>("res://collectibles/collectible/FX_Click_Positive_Arpeggiated_Fast_High.wav"),
            VolumeDb = -6,
            PitchScale = 0.8f
        };
        AddChild(_sound);
    }

    public override void _PhysicsProcess(double delta)
    {
        _time += (float)delta;
        QueueRedraw();
        var player = _gameManager.Player;
        if (!Lit && player != null && player.Enabled && (_area.OverlapsBody(player) || BoomerangIsNear()))
        {
            Lit = true;
            _sound.Play();
        }
    }

    /// <summary>The saw blade boomerang lights a switch it flies through.</summary>
    private bool BoomerangIsNear()
    {
        foreach (var node in GetTree().GetNodesInGroup("boomerang"))
        {
            if (node is Node2D b && b.GlobalPosition.DistanceTo(GlobalPosition) < 9)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Off again, unless its gate has opened. Called when the player respawns.</summary>
    public void ResetState()
    {
        if (!Locked)
        {
            Lit = false;
        }
    }

    private bool _savedLit;

    /// <summary>For the playtest bot: each try of a search starts with the switches lit as at its start.</summary>
    public void SaveSearchState() => _savedLit = Lit;

    public void RestoreSearchState() => Lit = _savedLit || Locked;

    public override void _Draw()
    {
        if (Lit)
        {
            DrawCircle(Vector2.Zero, 4.5f, On);
            DrawArc(Vector2.Zero, 6.5f + Mathf.Sin(_time * 4f) * 0.5f, 0, Mathf.Tau, 16, new Color(On, 0.5f), 1f);
        }
        else
        {
            DrawCircle(Vector2.Zero, 4.5f, new Color(Off, 0.4f));
            DrawArc(Vector2.Zero, 4.5f, 0, Mathf.Tau, 16, On, 1f);
        }
    }
}
