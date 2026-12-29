using System;
using System.Collections.Generic;
using ExtendedFormationEditor.UI.Plot;
using Noesis;
using SeaPower;

namespace ExtendedFormationEditor.UI;

/// <summary>Manages editor focus, Tab order and Sea Power typing ownership.</summary>
internal sealed class EditorFieldNavigation
{
    private readonly Brush selectionBrush = StationHighlight.CreateRowBrush();
    private readonly FrameworkElement focusTarget;
    private readonly List<TextBox> stationFields = new();
    private readonly List<TextBox> parameterFields = new();
    private TextBox nameField;
    private bool showingParameters;

    private List<TextBox> TabOrder => showingParameters ? parameterFields : stationFields;

    internal TextBox FocusedField { get; private set; }
    internal event Action StationFieldFocusReleased;
    internal event Action EnterConsumed;

    internal EditorFieldNavigation(FrameworkElement focusTarget)
    {
        this.focusTarget = focusTarget;
    }

    /// <summary>An editable name participates in typing ownership, not numeric Tab order.</summary>
    internal void RegisterNameField(TextBox field)
    {
        nameField = field;
        RegisterTextField(field);
    }

    internal void RegisterStationField(TextBox field)
    {
        stationFields.Add(field);
        RegisterTextField(field);
    }

    internal void RegisterParameter(TextBox field)
    {
        parameterFields.Add(field);
        RegisterTextField(field);
    }

    internal void ShowParameters(bool visible)
    {
        EndEditing();
        showingParameters = visible;
    }

    internal void ClearParameters()
    {
        EndEditing();
        parameterFields.Clear();
    }

    private void RegisterTextField(TextBox field)
    {
        // The selector hover brush already includes alpha. The native theme would
        // multiply it by another 25%, making selected text almost indistinguishable.
        field.SelectionBrush = selectionBrush;
        field.SelectionOpacity = 1f;
        field.PreviewMouseLeftButtonDown += (_, click) => HandleFirstClick(field, click);
        field.PreviewKeyDown += FinishOnEnter;
        field.GotKeyboardFocus += (_, _) =>
        {
            ClaimFocus(field);
            field.SelectAll();
        };
        field.LostKeyboardFocus += (_, _) => ReleaseField(field);
    }

    private void FinishOnEnter(object sender, KeyEventArgs key)
    {
        if (key.Key == Key.Return)
        {
            key.Handled = true;
            EnterConsumed?.Invoke();
            focusTarget.Focus();
        }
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

    /// <summary>Move focus within the visible tab's numeric fields.</summary>
    internal void MoveFieldFocus(bool backwards)
    {
        if (FocusedField == null || !FocusedField.IsKeyboardFocusWithin)
        {
            return;
        }

        if (FocusedField == nameField)
        {
            focusTarget.Focus();
            return;
        }

        int currentIndex = TabOrder.IndexOf(FocusedField);
        if (currentIndex >= 0)
        {
            FocusNextField(currentIndex, backwards);
        }
    }

    private void FocusNextField(int currentIndex, bool backwards)
    {
        List<TextBox> tabOrder = TabOrder;
        int step = backwards ? -1 : 1;
        int nextIndex = currentIndex;
        for (int remaining = tabOrder.Count - 1; remaining > 0; remaining--)
        {
            // Add the count so Shift+Tab from the first field wraps to the last.
            nextIndex = (nextIndex + step + tabOrder.Count) % tabOrder.Count;
            TextBox destination = tabOrder[nextIndex];
            if (!destination.IsEnabled)
            {
                continue;
            }

            destination.Focus();
            destination.BringIntoView();
            return;
        }

        // Refocusing the only enabled field would skip focus-loss formatting and plot expansion.
        focusTarget.Focus();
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

    private void ReleaseField(TextBox field)
    {
        if (FocusedField == field)
        {
            ReleaseFocus();
        }
    }

    internal void ReleaseFocus()
    {
        TextBox previousField = FocusedField;
        FocusedField = null;
        if (previousField == null)
        {
            return;
        }

        // Release game input before a selection callback can trigger a failing redraw.
        ReleaseTypingOwnership(previousField);
        if (stationFields.Contains(previousField))
        {
            StationFieldFocusReleased?.Invoke();
        }
    }

    private static void ReleaseTypingOwnership(TextBox previousField)
    {
        if (!Singleton<InputHandler>.InstanceExists())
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

    internal void EndEditing()
    {
        // Move the caret out of the field before hiding it. Focus loss can be synchronous.
        if (FocusedField?.IsKeyboardFocusWithin == true)
        {
            focusTarget.Focus();
        }

        if (FocusedField != null)
        {
            ReleaseFocus();
        }
    }

    internal void ClearStationFields()
    {
        EndEditing();
        stationFields.Clear();
    }
}
