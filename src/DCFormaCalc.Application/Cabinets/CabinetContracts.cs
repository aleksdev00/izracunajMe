using DCFormaCalc.Domain.Entities;

namespace DCFormaCalc.Application.Cabinets;

public sealed record CreateCabinetRequest(
    string Name,
    CabinetType Type,
    CabinetConfigurationDto Configuration,
    int PositionX,
    int PositionY,
    int RotationDegrees);

public sealed record CabinetConfigurationDto(
    int WidthMm,
    int HeightMm,
    int DepthMm,
    int DoorCount,
    int DrawerCount,
    int[] DrawerHeightsMm,
    int ShelfCount,
    HingeSide HingeSide,
    bool HasToeKick,
    int ToeKickHeightMm,
    int ToeKickDepthMm,
    bool HasBackPanel,
    string? MaterialCode,
    Guid? BoardSpecificationId);

public sealed record UpdateCabinetRequest(
    string? Name = null,
    CabinetConfigurationDto? Configuration = null,
    int? PositionX = null,
    int? PositionY = null,
    int? RotationDegrees = null);

public sealed record GenerateComponentsRequest(
    Guid ConstructionRuleId);

public sealed record CabinetSummaryDto(
    Guid Id,
    Guid KitchenId,
    string Name,
    CabinetType Type,
    CabinetConfigurationDto Configuration,
    int PositionX,
    int PositionY,
    int RotationDegrees,
    int ComponentCount,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset UpdatedAtUtc);

public sealed record CabinetDetailDto(
    Guid Id,
    Guid KitchenId,
    string Name,
    CabinetType Type,
    CabinetConfigurationDto Configuration,
    int PositionX,
    int PositionY,
    int RotationDegrees,
    IReadOnlyList<CabinetComponentDto> Components,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset UpdatedAtUtc);

public sealed record CabinetComponentDto(
    Guid Id,
    Guid CabinetId,
    string Name,
    ComponentType Type,
    int WidthMm,
    int HeightMm,
    int DepthMm,
    int Quantity,
    Guid MaterialId,
    Guid BoardSpecificationId,
    MachiningInstructionsDto Machining,
    string GrainDirection);

public sealed record MachiningInstructionsDto(
    IReadOnlyList<DrillHoleDto> DrillHoles,
    IReadOnlyList<EdgebandingRequirementDto> Edgebanding,
    IReadOnlyList<DadoCutDto> DadoCuts,
    IReadOnlyList<CutoutDto> Cutouts);

public sealed record DrillHoleDto(
    int X,
    int Y,
    int DiameterMm,
    int DepthMm,
    DrillSide Side);

public sealed record EdgebandingRequirementDto(
    EdgebandingEdge Edge,
    int ThicknessMm,
    string MaterialCode,
    EdgebandingType Type);

public sealed record DadoCutDto(
    int X,
    int Y,
    int WidthMm,
    int DepthMm,
    int LengthMm);

public sealed record CutoutDto(
    int X,
    int Y,
    int WidthMm,
    int HeightMm,
    int CornerRadiusMm);