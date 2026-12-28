using ExtendedFormationEditor.Core.Generators;
using Noesis;

namespace ExtendedFormationEditor.UI.Generators;

internal sealed class CirclePanel : IPatternPanel
{
    // Only successful numeric settings survive the window, never controls or station drafts.
    private static CircleParameters remembered = CircleParameters.Default;
    private ComboBox direction;
    private double radiusNm;
    private double startBearingDegrees;

    public string Name => "Circle";

    public FormationIcon Icon { get; } = new(
        (50, 30),
        (50, 6), (67, 13), (74, 30), (67, 47),
        (50, 54), (33, 47), (26, 30), (33, 13));

    private CircleParameters Parameters => new(
        (RotationDirection)direction.SelectedIndex, radiusNm, startBearingDegrees);

    public void CreateFields(GeneratorFields fields)
    {
        radiusNm = remembered.RadiusNm;
        startBearingDegrees = remembered.StartBearingDegrees;
        direction = fields.AddDirection(remembered.Direction);
        fields.AddRange("Radius (NM)", radiusNm, value => radiusNm = value);
        fields.AddBearing("Start bearing (°)", startBearingDegrees,
            value => startBearingDegrees = value);
    }

    public GeneratedLayout Generate(int followerCount)
    {
        return CircleGenerator.Generate(followerCount, Parameters);
    }

    public void RememberParameters() => remembered = Parameters;
}
