using ExtendedFormationEditor.Core.Generators;
using Noesis;

namespace ExtendedFormationEditor.UI.Generators;

internal sealed class LineAheadPanel : IPatternPanel
{
    private static LineAheadParameters remembered = LineAheadParameters.Default;
    private ComboBox leaderPosition;
    private double spacingNm;
    public string Name => "Line Ahead";

    public FormationIcon Icon { get; } = new(
        (50, 6),
        (50, 18), (50, 30), (50, 42), (50, 54));

    private LineAheadParameters Parameters => new(
        (LeaderPlacement)leaderPosition.SelectedIndex, spacingNm);

    public void CreateFields(GeneratorFields fields)
    {
        spacingNm = remembered.SpacingNm;
        leaderPosition = fields.AddLeaderPosition(remembered.LeaderPosition);
        fields.AddRange("Spacing (NM)", spacingNm, value => spacingNm = value);
    }

    public GeneratedLayout Generate(int followerCount)
    {
        return LineAheadGenerator.Generate(followerCount, Parameters);
    }

    public void RememberParameters() => remembered = Parameters;
}
