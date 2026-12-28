using ExtendedFormationEditor.Core.Generators;
using Noesis;

namespace ExtendedFormationEditor.UI.Generators;

internal sealed class EchelonPanel : IPatternPanel
{
    private static EchelonParameters remembered = EchelonParameters.Default;
    private ComboBox side;
    private double spacingNm;
    private double angleDegrees;
    public string Name => "Echelon";

    public FormationIcon Icon { get; } = new(
        (80, 9),
        (60, 23), (40, 37), (20, 51));

    private EchelonParameters Parameters => new(
        (FormationSide)side.SelectedIndex, spacingNm, angleDegrees);

    public void CreateFields(GeneratorFields fields)
    {
        spacingNm = remembered.SpacingNm;
        angleDegrees = remembered.AngleDegrees;
        side = fields.AddSide("Side", remembered.Side);
        fields.AddRange("Spacing (NM)", spacingNm, value => spacingNm = value);
        fields.AddAngle("Angle (°)", angleDegrees, value => angleDegrees = value);
    }

    public GeneratedLayout Generate(int followerCount)
    {
        return EchelonGenerator.Generate(followerCount, Parameters);
    }

    public void RememberParameters() => remembered = Parameters;
}
