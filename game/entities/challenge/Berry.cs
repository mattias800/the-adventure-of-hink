using Godot;
using Theadventureofhink.autoloads;

namespace Theadventureofhink.entities.challenge;

/// <summary>
/// An optional collectible on a harder side route, like Celeste's strawberries. Touch it to pick it up;
/// dying before leaving the room loses it again. The challenge rooms count them (group "berries").
/// Drawn in code.
/// </summary>
public partial class Berry : Node2D
{
    private static readonly Color Fill = new(0.95f, 0.3f, 0.4f);
    private static readonly Color Leaf = new(0.4f, 0.85f, 0.4f);

    private GameManager _gameManager;
    private Area2D _area;
    private AudioStreamPlayer2D _sound;
    private float _time;

    /// <summary>Touched, but the room isn't left yet: lost on death.</summary>
    public bool Held { get; private set; }

    /// <summary>Kept for good.</summary>
    public bool Collected { get; private set; }

    public override void _Ready()
    {
        _gameManager = GetNode<GameManager>(Singletons.GameManager);
        AddToGroup("berries");
        AddToGroup("reset_on_respawn");

        // Layer 0: the player's squish rays collide with areas.
        _area = new Area2D { CollisionLayer = 0, CollisionMask = 1, Monitorable = false };
        _area.AddChild(new CollisionShape2D { Shape = new CircleShape2D { Radius = 6 } });
        AddChild(_area);

        _sound = new AudioStreamPlayer2D
        {
            Stream = GD.Load<AudioStream>("res://collectibles/collectible/FX_Click_Positive_Arpeggiated_Fast_High.wav"),
            VolumeDb = -4,
            PitchScale = 1.6f
        };
        AddChild(_sound);
    }

    public override void _PhysicsProcess(double delta)
    {
        _time += (float)delta;
        QueueRedraw();
        var player = _gameManager.Player;
        if (!Held && !Collected && player != null && player.Enabled && _area.OverlapsBody(player))
        {
            Held = true;
            _sound.Play();
        }
    }

    /// <summary>Called by the challenge rooms when the player leaves the room with it.</summary>
    public void Keep()
    {
        if (Held)
        {
            Held = false;
            Collected = true;
        }
    }

    /// <summary>Dying drops a berry that wasn't brought out of the room.</summary>
    public void ResetState()
    {
        Held = false;
    }

    public override void _Draw()
    {
        if (Collected)
        {
            DrawCircle(Vector2.Zero, 3.5f, new Color(Fill, 0.15f));
            return;
        }

        var bob = Mathf.Sin(_time * 3f) * 1f;
        const float alpha = 1f;
        // A held berry follows Hink until he leaves the room.
        var c = Held ? ToLocal(_gameManager.Player.GlobalPosition + new Vector2(-7, -9)) : Vector2.Zero;
        c += new Vector2(0, bob);
        DrawCircle(c + new Vector2(0, 1), 3.5f, new Color(Fill, alpha));
        DrawCircle(c + new Vector2(-1, 0), 0.6f, new Color(1, 1, 0.7f, alpha));
        DrawLine(c + new Vector2(-2, -3), c + new Vector2(2, -3), new Color(Leaf, alpha), 1.5f);
    }
}
