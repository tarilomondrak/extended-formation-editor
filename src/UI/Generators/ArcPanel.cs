using ExtendedFormationEditor.Core.Generators;
using Noesis;

namespace ExtendedFormationEditor.UI.Generators;

internal sealed class ArcPanel : IPatternPanel
{
    private static ArcParameters remembered = ArcParameters.Default;
    private ComboBox direction;
    private double radiusNm;
    private double centreBearingDegrees;
    private double widthDegrees;

    public string Name => "Arc";

    public FormationIcon Icon { get; } = new(
        (50, 51),
        (12, 29), (28, 13), (50, 7), (72, 13), (88, 29));

    private ArcParameters Parameters => new(
        (RotationDirection)direction.SelectedIndex, radiusNm, centreBearingDegrees, widthDegrees);

    public void CreateFields(GeneratorFields fields)
    {
        radiusNm = remembered.RadiusNm;
        centreBearingDegrees = remembered.CentreBearingDegrees;
        widthDegrees = remembered.WidthDegrees;
        direction = fields.AddDirection(remembered.Direction);
        fields.AddRange("Radius (NM)", radiusNm, value => radiusNm = value);
        fields.AddBearing("Centre bearing (°)", centreBearingDegrees,
            value => centreBearingDegrees = value);
        fields.AddAngle("Arc width (°)", widthDegrees, value => widthDegrees = value);
    }

    public GeneratedLayout Generate(int followerCount)
    {
        return ArcGenerator.Generate(followerCount, Parameters);
    }

    public void RememberParameters() => remembered = Parameters;
}
