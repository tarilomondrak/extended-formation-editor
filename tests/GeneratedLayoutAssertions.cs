using ExtendedFormationEditor.Core.Generators;
using NUnit.Framework;

namespace ExtendedFormationEditor.Tests;

internal static class GeneratedLayoutAssertions
{
    internal static void AssertRejected(GeneratedLayout layout)
    {
        Assert.That(layout.IsValid, Is.False);
        Assert.That(layout.Positions, Is.Empty);
        Assert.That(layout.ErrorMessage, Is.Not.Null.And.Not.Empty);
    }
}
