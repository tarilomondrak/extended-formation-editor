using System;
using ExtendedFormationEditor.UI.Plot;
using Noesis;

namespace ExtendedFormationEditor.UI.Generators;

/// <summary>Keep selection visible over the native button's hover background.</summary>
internal sealed class FormationSelector
{
    private readonly Brush outline = new SolidColorBrush(Color.FromArgb(255, 0, 220, 245));
    private readonly Brush tint = StationHighlight.CreateRowBrush();
    private Button selectedButton;

    internal UniformGrid Root { get; } = new() { Rows = 1 };
    internal event Action<IPatternPanel> Selected;

    internal FormationSelector(params IPatternPanel[] patterns)
    {
        // The native button template resolves this brush for both hover and press.
        // Scope the override to the cards so the rest of the window keeps the game theme.
        Root.Resources = new ResourceDictionary { { "Brush.Button.BackgroundOver", tint } };

        foreach (IPatternPanel pattern in patterns)
        {
            Root.Children.Add(CreateButton(pattern));
        }
    }

    private Button CreateButton(IPatternPanel pattern)
    {
        var card = CreateCard(pattern);
        var button = new Button
        {
            Content = card,
            Padding = new Thickness(0),
            Margin = new Thickness(EditorStyle.CellMargin),
            HorizontalContentAlignment = HorizontalAlignment.Stretch,
            VerticalContentAlignment = VerticalAlignment.Stretch
        };
        button.Click += (_, _) => Select(button, card, pattern);

        return button;
    }

    private static Border CreateCard(IPatternPanel pattern)
    {
        var content = new StackPanel();
        content.Children.Add(pattern.Icon.Root);
        content.Children.Add(new TextBlock
        {
            Text = pattern.Name,
            TextAlignment = TextAlignment.Center,
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, EditorStyle.CellMargin, 0, 0)
        });

        return new Border
        {
            Child = content,
            IsHitTestVisible = false,
            Padding = new Thickness(0, EditorStyle.CellMargin, 0, EditorStyle.CellMargin),
            BorderThickness = new Thickness(EditorStyle.SeparatorThickness)
        };
    }

    private void Select(Button button, Border card, IPatternPanel pattern)
    {
        ClearSelection();
        selectedButton = button;
        button.Background = tint;
        card.BorderBrush = outline;
        Selected?.Invoke(pattern);
    }

    internal void ClearSelection()
    {
        if (selectedButton == null)
        {
            return;
        }

        selectedButton.ClearValue(Control.BackgroundProperty);
        ((Border)selectedButton.Content).BorderBrush = null;
        selectedButton = null;
    }
}
