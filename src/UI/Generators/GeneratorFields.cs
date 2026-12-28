using System;
using System.Globalization;
using ExtendedFormationEditor.Core;
using ExtendedFormationEditor.Core.Generators;
using Noesis;

namespace ExtendedFormationEditor.UI.Generators;

/// <summary>Builds parameter rows using the same numeric input rules as station edits.</summary>
internal sealed class GeneratorFields
{
    private readonly EditorFieldNavigation navigation;

    private readonly BearingReference reference;
    private bool formatting;

    internal StackPanel Root { get; } = new();
    internal event Action Changed;
    internal event Action EditFinished;

    internal GeneratorFields(EditorFieldNavigation navigation, BearingReference reference)
    {
        this.navigation = navigation;
        this.reference = reference;
    }

    internal void AddRange(string label, double rangeNm, Action<double> update)
    {
        string text = rangeNm.ToString("0.0###############", CultureInfo.InvariantCulture);
        AddNumber(label, text, input =>
            update(Polar.TryParseRange(input, out double value) ? value : double.NaN));
    }

    internal ComboBox AddDirection(RotationDirection direction)
    {
        return AddChoice("Direction", new[] { "Clockwise", "Counterclockwise" }, (int)direction);
    }

    internal ComboBox AddLeaderPosition(LeaderPlacement placement)
    {
        return AddChoice("Leader position",
            new[] { "Leader first", "Leader last" }, (int)placement);
    }

    internal ComboBox AddSide(string label, FormationSide side)
    {
        return AddChoice(label, new[] { "Port", "Starboard" }, (int)side);
    }

    internal void AddAngle(string label, double degrees, Action<double> update)
    {
        // Unlike compass bearings, wing angles and arc widths must not wrap or change sign.
        string text = degrees.ToString("0.################", CultureInfo.InvariantCulture);
        AddNumber(label, text, input =>
            update(Polar.TryParseDecimal(input, out double value) ? value : double.NaN));
    }

    internal void AddBearing(string label, double degrees, Action<double> update)
    {
        string text = degrees.ToString("000.################", CultureInfo.InvariantCulture);
        bool relative = reference == BearingReference.RelativeToBow;
        AddNumber(label, relative ? Polar.FormatBowInput(text) : text, input =>
            update(Polar.TryParseBearing(input, out double value) ? value : double.NaN), relative);
    }

    private void AddNumber(string label, string initialText, Action<string> update,
        bool formatBowBearing = false)
    {
        TextBox field = EditorStyle.CreateNumberField(initialText);
        navigation.RegisterParameter(field);
        AddRow(label, field);
        field.TextChanged += (_, _) =>
        {
            if (!formatting)
            {
                // Incomplete text must invalidate the proposal, not reuse the previous value.
                update(field.Text);
                Changed?.Invoke();
            }
        };
        field.LostKeyboardFocus += (_, _) => FinishNumber(field, formatBowBearing);
    }

    private void FinishNumber(TextBox field, bool formatBowBearing)
    {
        if (formatBowBearing)
        {
            // Noesis raises TextChanged synchronously. Formatting must not regenerate.
            formatting = true;
            try
            {
                field.Text = Polar.FormatBowInput(field.Text);
            }
            finally
            {
                formatting = false;
            }
        }

        EditFinished?.Invoke();
    }

    internal ComboBox AddChoice(string label, string[] choices, int selectedIndex)
    {
        var field = new ComboBox
        {
            Margin = new Thickness(EditorStyle.CellMargin),
            HorizontalAlignment = HorizontalAlignment.Stretch,
            ItemsSource = choices,
            SelectedIndex = selectedIndex
        };
        AddRow(label, field);
        field.SelectionChanged += (_, _) =>
        {
            if (field.SelectedIndex >= 0 && field.SelectedIndex != selectedIndex)
            {
                selectedIndex = field.SelectedIndex;
                Changed?.Invoke();
                EditFinished?.Invoke();
            }
        };

        return field;
    }

    private void AddRow(string label, FrameworkElement field)
    {
        var row = new Grid();
        var caption = new TextBlock
        {
            Text = label,
            Margin = new Thickness(EditorStyle.CellMargin),
            VerticalAlignment = VerticalAlignment.Center,
            TextWrapping = TextWrapping.Wrap
        };
        EditorStyle.AddColumn(row, caption, new GridLength(1, GridUnitType.Star));
        EditorStyle.AddColumn(row, field, new GridLength(2 * EditorStyle.NumberColumnWidth));
        Root.Children.Add(row);
    }
}
