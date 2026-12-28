namespace ExtendedFormationEditor.Core;

/// <summary>A station's bearing in the selected reference and range in nautical miles.</summary>
internal readonly struct FormationPosition
{
    internal double BearingDegrees { get; }
    internal double RangeNm { get; }

    internal bool IsValid => !double.IsNaN(BearingDegrees) && !double.IsInfinity(BearingDegrees) &&
        RangeNm > 0 && RangeNm <= Polar.MaximumRangeNm;

    internal FormationPosition(double bearingDegrees, double rangeNm)
    {
        BearingDegrees = bearingDegrees;
        RangeNm = rangeNm;
    }
}
