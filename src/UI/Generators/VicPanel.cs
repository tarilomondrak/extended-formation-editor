using ExtendedFormationEditor.Core.Generators;
using Noesis;

namespace ExtendedFormationEditor.UI.Generators;

internal sealed class VicPanel : IPatternPanel
{
    private static VicParameters remembered = VicParameters.Default;
    private ComboBox leaderPosition;
    private ComboBox firstSide;
    private double spacingNm;
    private double angleDegrees;

    public string Name => "Vic";

    public FormationIcon Icon { get; } = new(
        (50, 8),
        (32, 29), (68, 29),
        (14, 50), (86, 50));

    private VicParameters Parameters => new(
        (LeaderPlacement)leaderPosition.SelectedIndex, (FormationSide)firstSide.SelectedIndex,
        spacingNm, angleDegrees);

    public void CreateFields(GeneratorFields fields)
    {
        spacingNm = remembered.SpacingNm;
        angleDegrees = remembered.AngleDegrees;
        leaderPosition = fields.AddLeaderPosition(remembered.LeaderPosition);
        firstSide = fields.AddSide("First side", remembered.FirstSide);
        fields.AddRange("Spacing (NM)", spacingNm, value => spacingNm = value);
        fields.AddAngle("Angle (°)", angleDegrees, value => angleDegrees = value);
    }

    public GeneratedLayout Generate(int followerCount)
    {
        return VicGenerator.Generate(followerCount, Parameters);
    }

    public void RememberParameters() => remembered = Parameters;
}
