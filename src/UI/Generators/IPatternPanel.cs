using ExtendedFormationEditor.Core.Generators;

namespace ExtendedFormationEditor.UI.Generators;

/// <summary>Each pattern owns its selector caption and static diagram.</summary>
internal interface IPatternPanel
{
    string Name { get; }
    FormationIcon Icon { get; }
    void CreateFields(GeneratorFields fields);
    GeneratedLayout Generate(int followerCount);

    /// <summary>Keep only typed values, and only after the session accepts the batch.</summary>
    void RememberParameters();
}
