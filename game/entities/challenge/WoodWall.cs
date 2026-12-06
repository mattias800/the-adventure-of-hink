using Godot;

namespace Theadventureofhink.entities.challenge;

/// <summary>
/// A wall of wooden planks: solid and not climbable, but the saw blade boomerang sticks in it and makes
/// a foothold (see Boomerang). Place it at its top-left corner and set <see cref="Size"/> in pixels.
/// Drawn in code.
/// </summary>
public partial class WoodWall : Node2D
{
    [Export] public Vector2 Size = new(8, 8);

    private static readonly Color Plank = new(0.55f, 0.36f, 0.2f);
    private static readonly Color Seam = new(0.32f, 0.2f, 0.11f);

    public override void _Ready()
    {
        var body = new StaticBody2D();
        body.AddToGroup("wood");
        body.AddChild(new CollisionShape2D { Shape = new RectangleShape2D { Size = Size }, Position = Size / 2 });
        AddChild(body);
    }

    public override void _Draw()
    {
        DrawRect(new Rect2(Vector2.Zero, Size), Plank);
        // Vertical planks, 4 px wide, with a nail near the top and bottom of each.
        for (var x = 0f; x < Size.X; x += 4)
        {
            DrawLine(new Vector2(x, 0), new Vector2(x, Size.Y), Seam, 1f);
            for (var y = 2f; y < Size.Y; y += 8)
            {
                DrawRect(new Rect2(x + 1.5f, y, 1, 1), Seam);
            }
        }

        DrawRect(new Rect2(Vector2.Zero, Size), Seam, false, 1f);
    }
}
