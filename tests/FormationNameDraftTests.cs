using ExtendedFormationEditor.Core.Editing;
using NUnit.Framework;

namespace ExtendedFormationEditor.Tests;

internal sealed class FormationNameDraftTests
{
    [Test]
    public void RenameTrimsOuterSpacesAndPreservesInternalSpacing()
    {
        var draft = new FormationNameDraft("Escort") { Text = "  Group  Alpha  " };

        Assert.That(draft.TryPrepare("Escort", out string name, out _), Is.True);
        Assert.That(name, Is.EqualTo("Group  Alpha"));
    }

    [TestCase("")]
    [TestCase("   ")]
    public void BlankDraftCannotBeApplied(string text)
    {
        var draft = new FormationNameDraft("Escort") { Text = text };

        Assert.That(draft.TryPrepare("Escort", out string name, out string error), Is.False);
        Assert.That(name, Is.Null);
        Assert.That(error, Is.Not.Empty);
    }

    [TestCase("Escort", "Other")]
    [TestCase("New", "New")]
    [TestCase(" Escort ", "Escort")]
    public void NoReplacementWhenNoWriteIsNeeded(string text, string currentName)
    {
        var draft = new FormationNameDraft("Escort") { Text = text };

        Assert.That(draft.TryPrepare(currentName, out string name, out _), Is.True);
        Assert.That(name, Is.Null);
    }

    [Test]
    public void LiveRenameBecomesTheBaselineForLaterEdits()
    {
        var draft = new FormationNameDraft("Escort");
        draft.FollowLiveName("Other");

        Assert.That(draft.Text, Is.EqualTo("Other"));
        Assert.That(draft.HasChanges, Is.False);

        draft.Text = "New";
        Assert.That(draft.TryPrepare("Other", out string name, out _), Is.True);
        Assert.That(name, Is.EqualTo("New"));
    }

    [TestCase("New")]
    [TestCase("")]
    public void LiveRenamePreservesPendingInputAndConflictDetection(string text)
    {
        var draft = new FormationNameDraft("Escort") { Text = text };
        draft.FollowLiveName("Other");

        Assert.That(draft.Text, Is.EqualTo(text));
        Assert.That(draft.HasChanges, Is.True);
        Assert.That(draft.TryPrepare("Other", out _, out _), Is.False);
    }

    [Test]
    public void ConflictingRenameBlocksApplyWithoutDiscardingTheDraft()
    {
        var draft = new FormationNameDraft("Escort") { Text = "New" };

        Assert.That(draft.TryPrepare("Other", out string name, out string error), Is.False);
        Assert.That(name, Is.Null);
        Assert.That(error, Is.Not.Empty);
        Assert.That(draft.Text, Is.EqualTo("New"));
    }
}
