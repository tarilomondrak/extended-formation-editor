namespace ExtendedFormationEditor.Core.Editing;

/// <summary>Tracks a proposed name without overwriting a concurrent in-game rename.</summary>
internal sealed class FormationNameDraft
{
    private string originalName;

    internal string Text { get; set; }
    internal bool HasChanges => Text != originalName;

    internal FormationNameDraft(string name)
    {
        originalName = name;
        Text = name;
    }

    /// <summary>Follow an external rename only while there is no local edit to protect.</summary>
    internal void FollowLiveName(string name)
    {
        if (!HasChanges)
        {
            originalName = name;
            Text = name;
        }
    }

    /// <summary>A null replacement means the game should keep its current name.</summary>
    internal bool TryPrepare(string currentName, out string replacement, out string error)
    {
        replacement = null;
        error = null;
        if (!HasChanges)
        {
            return true;
        }

        if (string.IsNullOrWhiteSpace(Text))
        {
            error = "Enter a formation name or click Revert.";
            return false;
        }

        string proposedName = Text.Trim();
        if (proposedName == currentName)
        {
            return true;
        }

        if (currentName != originalName)
        {
            error = "Formation renamed elsewhere. Click Revert to reload it.";
            return false;
        }

        replacement = proposedName;
        return true;
    }
}
