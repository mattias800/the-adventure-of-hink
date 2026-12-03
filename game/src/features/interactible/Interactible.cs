using Godot;
using System;
using Theadventureofhink.utils;

public partial class Interactible : Area2D
{
    [Signal]
    public delegate void PlayerInteractedEventHandler();

    [Export]
    public bool IsActive = true;

    /// <summary>
    /// When set, a bubble with the interact key and this text (e.g. "C: Push") is shown instead of
    /// the speech bubble, so the player knows what interacting does.
    /// </summary>
    [Export]
    public string PromptText = "";

    private static readonly PackedScene ContextBubbleScene =
        GD.Load<PackedScene>("res://entities/interactions/context_bubble.tscn");

    private Node2D _bubble;

    private bool _playerIsInside;

    public override void _Ready()
    {
        var speechBubble = GetNode<Sprite2D>("SpeechBubble");
        _bubble = speechBubble;

        if (!string.IsNullOrEmpty(PromptText))
        {
            var contextBubble = ContextBubbleScene.Instantiate<ContextBubble>();
            AddChild(contextBubble);
            contextBubble.Position = speechBubble.Position;
            contextBubble.SetLabel($"{InputHints.KeyFor("interact")}: {PromptText}");
            speechBubble.Visible = false;
            _bubble = contextBubble;
        }

        _bubble.Scale = Vector2.Zero;
    }

    public override void _Process(double delta)
    {
        if (_playerIsInside && IsActive)
        {
            _bubble.Scale = Lerper.Lerp(_bubble.Scale, Vector2.One, 0.1f);
        }
        else
        {
            _bubble.Scale = Lerper.Lerp(_bubble.Scale, Vector2.Zero, 0.1f);
        }

        if (_playerIsInside && Input.IsActionJustPressed("interact") && IsActive)
        {
            Interact();
        }
    }

    public void Interact()
    {
        IsActive = false;
        EmitSignal(SignalName.PlayerInteracted);
    }

    public void Activate()
    {
        IsActive = true;
    }

    public new void OnBodyEntered(Node2D body)
    {
        if (CollisionUtil.IsPlayer(body))
        {
            _playerIsInside = true;
        }
    }


    public new void OnBodyExited(Node2D body)
    {
        if (CollisionUtil.IsPlayer(body))
        {
            _playerIsInside = false;
        }
    }
}
