using ExtendedFormationEditor.Core.Generators;
using Noesis;

namespace ExtendedFormationEditor.UI.Generators;

internal sealed class LineAbreastPanel : IPatternPanel
{
    private static LineAbreastParameters remembered = LineAbreastParameters.Default;
    private ComboBox leaderPosition;
    private ComboBox firstSide;
    private double spacingNm;
    public string Name => "Line Abreast";

    public FormationIcon Icon { get; } = new(
        (50, 30),
        (10, 30), (30, 30), (70, 30), (90, 30));

    private LineAbreastParameters Parameters => new(
        (LineAbreastLeader)leaderPosition.SelectedIndex, (FormationSide)firstSide.SelectedIndex,
        spacingNm);

    public void CreateFields(GeneratorFields fields)
    {
        spacingNm = remembered.SpacingNm;
        leaderPosition = fields.AddChoice("Leader position",
            new[] { "Centre", "Port end", "Starboard end" }, (int)remembered.LeaderPosition);
        firstSide = fields.AddSide("First side", remembered.FirstSide);
        fields.AddRange("Spacing (NM)", spacingNm, value => spacingNm = value);

        UpdateFirstSideAvailability();
        leaderPosition.SelectionChanged += (_, _) => UpdateFirstSideAvailability();
    }

    private void UpdateFirstSideAvailability()
    {
        firstSide.IsEnabled = leaderPosition.SelectedIndex == (int)LineAbreastLeader.Centre;
    }

    public GeneratedLayout Generate(int followerCount)
    {
        return LineAbreastGenerator.Generate(followerCount, Parameters);
    }

    public void RememberParameters() => remembered = Parameters;
}
