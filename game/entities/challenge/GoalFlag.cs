using Godot;

namespace Theadventureofhink.entities.challenge;

/// <summary>A flag on a pole that waves: marks the end of a chapter. The node sits at the pole's foot.</summary>
public partial class GoalFlag : Node2D
{
    private float _time;

    public override void _Process(double delta)
    {
        _time += (float)delta;
        QueueRedraw();
    }

    public override void _Draw()
    {
        DrawLine(new Vector2(0, 0), new Vector2(0, -24), new Color(0.85f, 0.8f, 0.7f), 1f);
        var wave = Mathf.Sin(_time * 5f);
        Vector2[] flag =
        [
            new(0.5f, -24), new(10, -22 + wave), new(0.5f, -18)
        ];
        DrawColoredPolygon(flag, new Color(1f, 0.85f, 0.3f));
    }
}
