namespace ExtendedFormationEditor.Core.Generators;

/// <summary>Slants one wing aft from the 090°/270° front line towards 180°.</summary>
internal static class EchelonGenerator
{
    internal static GeneratedLayout Generate(int followerCount, EchelonParameters parameters)
    {
        double angleDegrees = parameters.AngleDegrees;
        if (double.IsNaN(angleDegrees) || angleDegrees < 0 || angleDegrees > 90)
        {
            return GeneratedLayout.Failure("Enter an angle from 0 to 90 degrees.");
        }

        if (parameters.Side is not (FormationSide.Port or FormationSide.Starboard))
        {
            return GeneratedLayout.Failure("Select a side.");
        }

        double bearingDegrees = parameters.Side == FormationSide.Port
            ? 270 - angleDegrees
            : 90 + angleDegrees;

        return LinearLayout.SingleWing(followerCount, parameters.SpacingNm, bearingDegrees);
    }
}
