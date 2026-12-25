using System;
using System.Collections.Generic;
using ExtendedFormationEditor.Core;
using Noesis;
using SeaPower;
using SeapowerUI;

namespace ExtendedFormationEditor.UI;

/// <summary>Builds the numeric editor and coordinates keyboard focus with Sea Power.</summary>
internal sealed class StationPanel
{
    private const float NumberColumnWidth = 102 + 2 * EditorStyle.CellMargin;
    private const int RelativeIndex = 0;
    private const int GridNorthIndex = 1;

    private readonly MainGameView host;
    private readonly Brush highlightBrush;
    private readonly Brush activeRowBrush = StationHighlight.CreateRowBrush();
    private Grid activeRow;
    private readonly Action<Exception> onCommandError;
    private readonly StackPanel stationHeader = new() { Focusable = true };
    private readonly StackPanel stationList = new();
    private readonly List<TextBox> tabOrder = new();
    private readonly TextBlock waypointWarning = new()
    {
        TextWrapping = TextWrapping.Wrap,
        Margin = new Thickness(EditorStyle.CellMargin)
    };
    private readonly ComboBox bearingReference = new()
    {
        Margin = new Thickness(EditorStyle.CellMargin),
        HorizontalAlignment = HorizontalAlignment.Stretch,
        ItemsSource = new[] { "Relative to bow", "True / grid north" }
    };
    private int activeReferenceIndex = -1;
    private readonly TextBlock status = new()
    {
        TextWrapping = TextWrapping.Wrap,
        Margin = new Thickness(EditorStyle.CellMargin)
    };

    internal event Action<StationPreview> ActiveStationChanged;
    internal event Action FieldLostFocus;
    internal FormationSummary Summary { get; } = new();
    internal TextBox FocusedField { get; private set; }
    internal Grid Root { get; }

    internal StationPanel(MainGameView host, Action<Exception> onCommandError,
        Action<BearingReference> changeReference, Action revert, Action apply)
    {
        this.host = host;
        this.onCommandError = onCommandError;
        highlightBrush = host.TryFindResource("Brush.Foreground.Highlight") as Brush;
        RegisterNameField(Summary.NameField);
        Root = BuildLayout(changeReference, revert, apply);
    }

    private Grid BuildLayout(
        Action<BearingReference> changeReference, Action revert, Action apply)
    {
        // Match the snapping footer's outer insets, including each control's own margin.
        const float panelMargin = EditorStyle.PanelInset - EditorStyle.CellMargin;
        var layout = new Grid { Margin = new Thickness(panelMargin) };
        stationHeader.Children.Add(FormationControls(changeReference));
        stationHeader.Children.Add(Summary.Details);
        stationHeader.Children.Add(StationColumns(
            Label("Ship"),
            Label("Bearing (°)", TextAlignment.Center),
            Label("Range (NM)", TextAlignment.Center)));
        AddRow(layout, stationHeader);
        AddRow(layout, ScrollableStations(), fillRemainingSpace: true);

        AddRow(layout, waypointWarning);
        AddRow(layout, status);

        AddRow(layout, FooterButtons(revert, apply));

        return layout;
    }

    private Grid FormationControls(Action<BearingReference> changeReference)
    {
        var controls = new Grid();
        AddColumn(controls, Summary.NameField, new GridLength(1, GridUnitType.Star));
        AddColumn(controls, bearingReference, new GridLength(2 * NumberColumnWidth));
        bearingReference.SelectionChanged += (_, _) => SelectReference(changeReference);

        return controls;
    }

    internal void SetBearingReference(BearingReference selected, bool modeChanged)
    {
        waypointWarning.Text = modeChanged
            ? "Changing mode replaces waypoints for ALL followers on Apply."
            : "Apply replaces waypoints for edited ships only.";
        // Set the expected index first: Noesis also fires SelectionChanged for code updates.
        activeReferenceIndex = selected == BearingReference.RelativeToBow
            ? RelativeIndex : GridNorthIndex;
        bearingReference.SelectedIndex = activeReferenceIndex;
    }

    private void SelectReference(Action<BearingReference> changeReference)
    {
        int selectedIndex = bearingReference.SelectedIndex;
        if (selectedIndex < 0 || selectedIndex == activeReferenceIndex)
        {
            return;
        }

        try
        {
            changeReference(selectedIndex == RelativeIndex
                ? BearingReference.RelativeToBow
                : BearingReference.GridNorth);
        }
        catch (Exception exception)
        {
            onCommandError(exception);
        }

        // A successful load updates the active index. Restore it if edits blocked the switch.
        if (selectedIndex != activeReferenceIndex)
        {
            bearingReference.SelectedIndex = activeReferenceIndex;
        }
    }

    private StackPanel FooterButtons(Action revert, Action apply)
    {
        var buttons = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right
        };
        buttons.Children.Add(CreateButton("Revert", revert));
        buttons.Children.Add(CreateButton("Apply", apply));

        return buttons;
    }

    private void ReleaseField(TextBox field)
    {
        if (FocusedField == field)
        {
            ReleaseFocus();
        }
    }

    internal void SetStatus(string message)
    {
        status.Text = message;
    }

    internal void ClearStations()
    {
        if (Summary.NameField.IsKeyboardFocusWithin)
        {
            stationHeader.Focus();
        }
        ReleaseFocus();
        tabOrder.Clear();
        stationList.Children.Clear();
    }

    internal (TextBlock nameLine, TextBox bearingField, TextBox rangeField) AddStation(
        string name, string shipClass, string bearing, string range,
        StationPreview preview, bool isLeader)
    {
        TextBlock nameLine = HighlightedName(name);
        StackPanel shipLabel = ShipLabel(nameLine, shipClass, isLeader);
        TextBox bearingField = CreateNumberField(bearing, !isLeader);
        TextBox rangeField = CreateNumberField(range, !isLeader);
        Grid row = StationColumns(shipLabel, bearingField, rangeField);

        // Register once: a follower can return to formation while the window is open.
        if (!isLeader)
        {
            RegisterEditableField(bearingField, row, preview);
            RegisterEditableField(rangeField, row, preview);
        }

        stationList.Children.Add(row);

        return (nameLine, bearingField, rangeField);
    }

    private TextBlock HighlightedName(string name)
    {
        TextBlock label = Label(name, margin: 0);
        if (highlightBrush != null)
        {
            label.Foreground = highlightBrush;
        }

        return label;
    }

    private static StackPanel ShipLabel(TextBlock nameLine, string shipClass, bool isLeader)
    {
        var label = new StackPanel
        {
            Margin = new Thickness(EditorStyle.CellMargin),
            VerticalAlignment = VerticalAlignment.Center,
            ToolTip = nameLine.Text
        };
        label.Children.Add(isLeader ? WithLeaderIcon(nameLine) : nameLine);

        if (!string.IsNullOrWhiteSpace(shipClass))
        {
            label.Children.Add(Label(shipClass, margin: 0));
            label.ToolTip = $"{nameLine.Text}\n{shipClass}";
        }

        return label;
    }

    private static Grid WithLeaderIcon(TextBlock name)
    {
        // Reserve room for the crown even when a long ship name is trimmed.
        var line = new Grid { HorizontalAlignment = HorizontalAlignment.Left };
        var crown = new Noesis.Path
        {
            Width = 14,
            Height = 14,
            Margin = new Thickness(0, 0, EditorStyle.ControlSpacing, 0),
            VerticalAlignment = VerticalAlignment.Center,
            ToolTip = "Formation leader",
            Stroke = name.Foreground,
            StrokeThickness = 1.2f,
            Data = Geometry.Parse("M1,3 L4,6 7,1 10,6 13,3 12,10 2,10 Z M2,13 L12,13")
        };
        AddColumn(line, crown, GridLength.Auto);
        AddColumn(line, name, new GridLength(1, GridUnitType.Star));

        return line;
    }

    private static TextBox CreateNumberField(string text, bool editable)
    {
        return new TextBox
        {
            Text = text,
            IsEnabled = editable,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(EditorStyle.CellMargin),
            TextAlignment = TextAlignment.Center
        };
    }

    private void RegisterTextField(TextBox field)
    {
        field.PreviewMouseLeftButtonDown += (_, click) => HandleFirstClick(field, click);
        field.GotKeyboardFocus += (_, _) =>
        {
            ClaimFocus(field);
            field.SelectAll();
        };
        field.LostKeyboardFocus += (_, _) => ReleaseField(field);
    }

    private void RegisterNameField(TextBox field)
    {
        RegisterTextField(field);
        field.PreviewKeyDown += (_, key) =>
        {
            if (key.Key == Key.Return)
            {
                key.Handled = true;
                stationHeader.Focus();
            }
        };
    }

    private void RegisterEditableField(TextBox field, Grid row, StationPreview preview)
    {
        tabOrder.Add(field);
        RegisterTextField(field);
        field.GotKeyboardFocus += (_, _) => HighlightRow(row, preview);
        field.LostKeyboardFocus += (_, _) => FieldLostFocus?.Invoke();
    }

    private void HighlightRow(Grid row, StationPreview preview)
    {
        if (activeRow != null)
        {
            activeRow.Background = null;
        }

        activeRow = row;
        if (row != null)
        {
            row.Background = activeRowBrush;
        }

        ActiveStationChanged?.Invoke(preview);
    }

    private static void HandleFirstClick(TextBox field, MouseButtonEventArgs click)
    {
        if (field.IsKeyboardFocusWithin)
        {
            return;
        }

        // Suppress caret placement only on the click that triggers SelectAll.
        field.Focus();
        click.Handled = true;
    }

    internal void MoveFieldFocus(bool backwards)
    {
        if (FocusedField == null || !FocusedField.IsKeyboardFocusWithin)
        {
            return;
        }

        if (FocusedField == Summary.NameField)
        {
            stationHeader.Focus();
            return;
        }

        int currentIndex = tabOrder.IndexOf(FocusedField);
        if (currentIndex < 0)
        {
            return;
        }

        int step = backwards ? -1 : 1;
        // Add the count so Shift+Tab from the first field wraps to the last.
        int nextIndex = currentIndex;
        do
        {
            nextIndex = (nextIndex + step + tabOrder.Count) % tabOrder.Count;
        }
        while (nextIndex != currentIndex && !tabOrder[nextIndex].IsEnabled);

        TextBox destination = tabOrder[nextIndex];
        destination.Focus();
        destination.BringIntoView();
    }

    private void ClaimFocus(TextBox field)
    {
        FocusedField = field;

        // Sea Power checks these flags before interpreting keystrokes as game orders.
        if (!Singleton<InputHandler>.InstanceExists())
        {
            return;
        }

        var input = Singleton<InputHandler>.Instance;
        input.typingElement = field;
        input.typingActive = true;
    }

    internal void ReleaseFocus()
    {
        TextBox previousField = FocusedField;
        FocusedField = null;
        HighlightRow(null, null);
        if (previousField == null || !Singleton<InputHandler>.InstanceExists())
        {
            return;
        }

        // Another game window may have claimed focus since our last event.
        var input = Singleton<InputHandler>.Instance;
        if (input.typingElement == previousField)
        {
            input.typingActive = false;
            input.typingElement = null;
        }
    }

    private ScrollViewer ScrollableStations()
    {
        var viewer = new ScrollViewer
        {
            Content = stationList,
            HorizontalContentAlignment = HorizontalAlignment.Stretch,
            Template = (ControlTemplate)host.TryFindResource("WindowScrollView"),
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled
        };

        // The header stays outside the scrolling area. Match its right inset to the
        // actual space taken by the scrollbar, including at different UI scales.
        viewer.SizeChanged += (_, _) => AlignHeader(viewer);
        stationList.SizeChanged += (_, _) => AlignHeader(viewer);

        return viewer;
    }

    private void AlignHeader(ScrollViewer viewer)
    {
        float rightInset = Math.Max(0, viewer.ActualWidth - stationList.ActualWidth);
        stationHeader.Margin = new Thickness(0, 0, rightInset, 0);
    }

    private static void AddRow(
        Grid layout, FrameworkElement content, bool fillRemainingSpace = false)
    {
        Grid.SetRow(content, layout.RowDefinitions.Count);
        layout.RowDefinitions.Add(new RowDefinition
        {
            Height = fillRemainingSpace ? new GridLength(1, GridUnitType.Star) : GridLength.Auto
        });
        layout.Children.Add(content);
    }

    // Star sizing gives the ship name all space left after the two numeric columns.
    private static Grid StationColumns(UIElement ship, UIElement bearing, UIElement range)
    {
        var row = new Grid();
        AddColumn(row, ship, new GridLength(1, GridUnitType.Star));
        AddColumn(row, bearing, new GridLength(NumberColumnWidth));
        AddColumn(row, range, new GridLength(NumberColumnWidth));

        return row;
    }

    private static void AddColumn(Grid row, UIElement content, GridLength width)
    {
        Grid.SetColumn(content, row.ColumnDefinitions.Count);
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = width });
        row.Children.Add(content);
    }

    private static TextBlock Label(
        string text, TextAlignment alignment = TextAlignment.Left,
        float margin = EditorStyle.CellMargin)
    {
        return new TextBlock
        {
            Text = text,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            TextAlignment = alignment,
            Margin = new Thickness(margin),
            VerticalAlignment = VerticalAlignment.Center,
            TextTrimming = TextTrimming.CharacterEllipsis
        };
    }

    private Button CreateButton(string caption, Action action)
    {
        var button = new Button
        {
            Content = caption,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            Margin = new Thickness(EditorStyle.CellMargin),
            MinWidth = 94
        };
        // Noesis dispatches clicks outside Unity's Update callback. Catch failures here
        // so the editor can invalidate a partially applied batch and report the error.
        button.Click += (_, _) =>
        {
            try
            {
                action();
            }
            catch (Exception exception)
            {
                onCommandError(exception);
            }
        };

        return button;
    }
}
