using Godot;
using Theadventureofhink.autoloads;

namespace Theadventureofhink.entities.challenge;

/// <summary>
/// A floating crystal that gives back the dash (and climbing stamina) when Hink touches it in the air,
/// like Celeste's refill crystals. It is only used up when there is something to give back, so a
/// player who still has the dash passes through it and can come back for it. Grows back after
/// <see cref="RespawnTime"/>, or at once when the player respawns. Drawn in code: no art needed.
/// </summary>
public partial class DashCrystal : Node2D
{
    [Export] public float RespawnTime = 2.5f;

    private static readonly Color Fill = new(0.35f, 0.95f, 0.55f);
    private static readonly Color Edge = new(0.85f, 1f, 0.9f);

    private GameManager _gameManager;
    private Area2D _area;
    private AudioStreamPlayer2D _sound;
    private bool _active = true;
    private float _time;

    public override void _Ready()
    {
        _gameManager = GetNode<GameManager>(Singletons.GameManager);
        AddToGroup("reset_on_respawn");

        // Layer 0: the player's squish rays collide with areas, so keep this area off every layer.
        _area = new Area2D { CollisionLayer = 0, CollisionMask = 1, Monitorable = false };
        _area.AddChild(new CollisionShape2D { Shape = new CircleShape2D { Radius = 6 } });
        AddChild(_area);

        _sound = new AudioStreamPlayer2D
        {
            Stream = GD.Load<AudioStream>("res://collectibles/collectible/FX_Click_Positive_Arpeggiated_Fast_High.wav"),
            VolumeDb = -8,
            PitchScale = 1.3f
        };
        AddChild(_sound);
    }

    public override void _PhysicsProcess(double delta)
    {
        _time += (float)delta;
        QueueRedraw();

        if (!_active)
        {
            if (_time >= RespawnTime)
            {
                ResetState();
            }

            return;
        }

        var player = _gameManager.Player;
        if (player == null || !player.Enabled || !_area.OverlapsBody(player))
        {
            return;
        }

        var controller = player.PlatformController;
        var needsRefill = controller.DashesLeft < controller.NumDashes ||
                          controller.WallGrabTimeLeft < controller.WallGrabTimeLimit;
        if (!needsRefill || player.IsOnFloor())
        {
            return;
        }

        controller.DashesLeft = controller.NumDashes;
        controller.WallGrabTimeLeft = controller.WallGrabTimeLimit;
        _active = false;
        _time = 0;
        _sound.Play();
    }

    /// <summary>Whole again. Called when the player respawns, and by the playtest bot.</summary>
    public void ResetState()
    {
        _active = true;
        _time = 0;
        QueueRedraw();
    }

    public override void _Draw()
    {
        var bob = _active ? Mathf.Sin(_time * 3f) * 1.5f : 0f;
        Vector2[] diamond =
        [
            new(0, -6 + bob), new(5, bob), new(0, 6 + bob), new(-5, bob)
        ];

        if (_active)
        {
            DrawColoredPolygon(diamond, Fill);
            DrawPolyline([..diamond, diamond[0]], Edge, 1f);
        }
        else
        {
            // A faint outline shows where it will grow back.
            var growing = Mathf.Clamp(_time / RespawnTime, 0f, 1f);
            DrawPolyline([..diamond, diamond[0]], new Color(Fill, 0.15f + 0.35f * growing), 1f);
        }
    }
}
