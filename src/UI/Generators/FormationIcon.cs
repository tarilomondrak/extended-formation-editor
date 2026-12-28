using Noesis;

namespace ExtendedFormationEditor.UI.Generators;

/// <summary>Fixed diagram in 100 × 60 canvas coordinates, independent of the live plot.</summary>
internal sealed class FormationIcon
{
    private const float Scale = 0.5f;
    private const float DotDiameter = 3.5f;

    internal Canvas Root { get; } = new()
    {
        Width = 100 * Scale,
        Height = 60 * Scale,
        HorizontalAlignment = HorizontalAlignment.Center,
        IsHitTestVisible = false
    };

    internal FormationIcon((int x, int y) leader, params (int x, int y)[] followers)
    {
        AddDot(leader, new SolidColorBrush(Color.FromArgb(255, 255, 255, 255)));
        var followerBrush = new SolidColorBrush(Color.FromArgb(255, 255, 83, 65));
        foreach (var follower in followers)
        {
            AddDot(follower, followerBrush);
        }
    }

    private void AddDot((int x, int y) centre, Brush brush)
    {
        var dot = new Ellipse { Width = DotDiameter, Height = DotDiameter, Fill = brush };
        Canvas.SetLeft(dot, centre.x * Scale - DotDiameter / 2);
        Canvas.SetTop(dot, centre.y * Scale - DotDiameter / 2);
        Root.Children.Add(dot);
    }
}
