using System;
using System.Collections.Generic;

namespace ExtendedFormationEditor.Core.Generators;

/// <summary>One complete proposal in follower order, or an error with no usable targets.</summary>
internal sealed class GeneratedLayout
{
    internal IReadOnlyList<FormationPosition> Positions { get; }
    internal string ErrorMessage { get; }
    internal bool IsValid => ErrorMessage == null;

    private GeneratedLayout(FormationPosition[] positions, string errorMessage)
    {
        Positions = Array.AsReadOnly(positions);
        ErrorMessage = errorMessage;
    }

    internal static GeneratedLayout Failure(string message)
    {
        if (string.IsNullOrWhiteSpace(message))
        {
            throw new ArgumentException("A rejected layout needs an explanation.", nameof(message));
        }

        return new GeneratedLayout(Array.Empty<FormationPosition>(), message);
    }

    internal static GeneratedLayout Create(IReadOnlyList<FormationPosition> positions)
    {
        if (positions.Count == 0)
        {
            return Failure("No editable followers.");
        }

        var targets = new FormationPosition[positions.Count];
        for (int index = 0; index < targets.Length; index++)
        {
            FormationPosition position = positions[index];
            if (!position.IsValid)
            {
                string reason = position.HasFiniteBearing
                    ? $"Range must be above 0 and at most {Polar.MaximumRangeNm} NM."
                    : "Bearing must be a finite number.";

                return Failure($"Invalid position for follower {index + 1}. {reason}");
            }

            targets[index] = new FormationPosition(
                Polar.Wrap(position.BearingDegrees), position.RangeNm);
        }

        return new GeneratedLayout(targets, null);
    }
}
