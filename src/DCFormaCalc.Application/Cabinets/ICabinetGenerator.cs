using DCFormaCalc.Domain.Entities;

namespace DCFormaCalc.Application.Cabinets;

public interface ICabinetGenerator
{
    Cabinet Generate(CabinetType type, CabinetConfiguration configuration, ConstructionRule ruleSet);
    IReadOnlyList<CabinetComponent> GenerateComponents(Cabinet cabinet, ConstructionRule ruleSet);
    CabinetComponent GenerateComponent(Cabinet cabinet, ComponentType type, ConstructionRule ruleSet, int index = 0);
}