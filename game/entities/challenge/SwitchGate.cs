using System.Linq;
using Godot;

namespace Theadventureofhink.entities.challenge;

/// <summary>
/// A solid gate that opens for good once every <see cref="TouchSwitch"/> under the same parent node
/// is lit. Place it at its top-left corner and set <see cref="Size"/> in pixels. Drawn in code: one
/// small light per switch shows how many are left.
/// </summary>
public partial class SwitchGate : Node2D
{
    [Export] public Vector2 Size = new(8, 24);

    private static readonly Color GateColor = new(0.55f, 0.45f, 0.3f);
    private static readonly Color LightOn = new(1f, 0.85f, 0.3f);

    private CollisionShape2D _shape;
    private TouchSwitch[] _switches = [];
    private bool _open;
    private float _openTime;
    private AudioStreamPlayer2D _sound;

    public override void _Ready()
    {
        var body = new StaticBody2D();
        _shape = new CollisionShape2D
        {
            Shape = new RectangleShape2D { Size = Size },
            Position = Size / 2
        };
        body.AddChild(_shape);
        AddChild(body);

        _sound = new AudioStreamPlayer2D
        {
            Stream = GD.Load<AudioStream>("res://src/features/boomerang/audio/Arrow_Hit_Wood_01.wav"),
            VolumeDb = -4,
            PitchScale = 0.6f
        };
        AddChild(_sound);

        // Switches may come after the gate in the tree, so look for them once everything is ready.
        Callable.From(FindSwitches).CallDeferred();
    }

    private void FindSwitches()
    {
        _switches = GetParent().GetChildren().OfType<TouchSwitch>().ToArray();
    }

    public override void _PhysicsProcess(double delta)
    {
        if (_open)
        {
            _openTime += (float)delta;
            QueueRedraw();
            return;
        }

        QueueRedraw();
        if (_switches.Length > 0 && _switches.All(s => s.Lit))
        {
            _open = true;
            _shape.SetDeferred(CollisionShape2D.PropertyName.Disabled, true);
            _sound.Play();
            foreach (var s in _switches)
            {
                s.Locked = true;
            }
        }
    }

    public override void _Draw()
    {
        if (_open)
        {
            // Sinks into the floor and fades.
            var t = Mathf.Clamp(_openTime * 3f, 0f, 1f);
            if (t < 1f)
            {
                var r = new Rect2(0, Size.Y * t, Size.X, Size.Y * (1 - t));
                DrawRect(r, new Color(GateColor, 1 - t));
            }

            DrawRect(new Rect2(0, Size.Y - 1, Size.X, 1), new Color(GateColor, 0.6f));
            return;
        }

        DrawRect(new Rect2(Vector2.Zero, Size), GateColor);
        for (var x = 2f; x < Size.X; x += 4f)
        {
            DrawLine(new Vector2(x, 0), new Vector2(x, Size.Y), GateColor.Darkened(0.3f), 1f);
        }

        // One light per switch, top to bottom.
        for (var i = 0; i < _switches.Length; i++)
        {
            var at = new Vector2(Size.X / 2, 4 + i * 5);
            DrawCircle(at, 1.5f, _switches[i].Lit ? LightOn : new Color(0.2f, 0.15f, 0.1f));
        }
    }
}
