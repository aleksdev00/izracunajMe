using DCFormaCalc.Application.Common.Interfaces;
using DCFormaCalc.Application.Common.Models;
using DCFormaCalc.Domain.Entities;

namespace DCFormaCalc.Application.Cabinets;

public sealed class CabinetService(
    ICurrentUserService currentUser,
    ICabinetRepository cabinetRepository,
    IKitchenRepository kitchenRepository,
    IConstructionRuleRepository constructionRuleRepository,
    ICabinetGenerator cabinetGenerator) : ICabinetService
{
    public async Task<ServiceResult<IReadOnlyList<CabinetSummaryDto>>> ListCabinetsAsync(Guid kitchenId, CancellationToken cancellationToken = default)
    {
        if (!currentUser.IsAuthenticated || currentUser.UserId is null)
        {
            return ServiceResult<IReadOnlyList<CabinetSummaryDto>>.Failure("unauthorized", "User must be authenticated.");
        }

        var userId = currentUser.UserId.Value;

        // Verify kitchen ownership
        var kitchen = await kitchenRepository.GetByIdForOwnerAsync(kitchenId, userId, cancellationToken);
        if (kitchen is null)
        {
            return ServiceResult<IReadOnlyList<CabinetSummaryDto>>.Failure("not_found", "Kitchen not found.");
        }

        var cabinets = await cabinetRepository.ListByKitchenAsync(kitchenId, cancellationToken);

        var result = cabinets.Select(MapToSummary).ToList();
        return ServiceResult<IReadOnlyList<CabinetSummaryDto>>.Success(result);
    }

    public async Task<ServiceResult<CabinetDetailDto>> GetCabinetAsync(Guid cabinetId, CancellationToken cancellationToken = default)
    {
        if (!currentUser.IsAuthenticated || currentUser.UserId is null)
        {
            return ServiceResult<CabinetDetailDto>.Failure("unauthorized", "User must be authenticated.");
        }

        var userId = currentUser.UserId.Value;
        var cabinet = await cabinetRepository.GetByIdWithComponentsAsync(cabinetId, cancellationToken);

        if (cabinet is null || !cabinet.IsOwnedBy(userId))
        {
            return ServiceResult<CabinetDetailDto>.Failure("not_found", "Cabinet not found.");
        }

        return ServiceResult<CabinetDetailDto>.Success(MapToDetail(cabinet));
    }

    public async Task<ServiceResult<CabinetDetailDto>> CreateCabinetAsync(Guid kitchenId, CreateCabinetRequest request, CancellationToken cancellationToken = default)
    {
        if (!currentUser.IsAuthenticated || currentUser.UserId is null)
        {
            return ServiceResult<CabinetDetailDto>.Failure("unauthorized", "User must be authenticated.");
        }

        var userId = currentUser.UserId.Value;

        // Verify kitchen ownership
        var kitchen = await kitchenRepository.GetByIdForOwnerAsync(kitchenId, userId, cancellationToken);
        if (kitchen is null)
        {
            return ServiceResult<CabinetDetailDto>.Failure("not_found", "Kitchen not found.");
        }

        // Get user's default construction rule or create default
        var ruleSet = await constructionRuleRepository.GetDefaultForUserAsync(userId, cancellationToken);
        if (ruleSet is null)
        {
            ruleSet = new ConstructionRule(userId, "Default System 32");
        }

        // Convert DTO to domain configuration
        var configuration = new CabinetConfiguration(
            request.Configuration.WidthMm,
            request.Configuration.HeightMm,
            request.Configuration.DepthMm,
            request.Configuration.DoorCount,
            request.Configuration.DrawerCount,
            request.Configuration.DrawerHeightsMm,
            request.Configuration.ShelfCount,
            request.Configuration.HingeSide,
            request.Configuration.HasToeKick,
            request.Configuration.ToeKickHeightMm,
            request.Configuration.ToeKickDepthMm,
            request.Configuration.HasBackPanel,
            request.Configuration.MaterialCode,
            request.Configuration.BoardSpecificationId);

        // Create cabinet entity
        var cabinet = new Cabinet(
            userId,
            kitchenId,
            request.Name,
            request.Type,
            configuration,
            request.PositionX,
            request.PositionY,
            request.RotationDegrees);

        // Generate components
        var components = cabinetGenerator.GenerateComponents(cabinet, ruleSet);
        foreach (var component in components)
        {
            cabinet.AddComponent(component);
        }

        await cabinetRepository.AddAsync(cabinet, cancellationToken);
        await cabinetRepository.SaveChangesAsync(cancellationToken);

        return ServiceResult<CabinetDetailDto>.Success(MapToDetail(cabinet));
    }

    public async Task<ServiceResult<CabinetDetailDto>> UpdateCabinetAsync(Guid cabinetId, UpdateCabinetRequest request, CancellationToken cancellationToken = default)
    {
        if (!currentUser.IsAuthenticated || currentUser.UserId is null)
        {
            return ServiceResult<CabinetDetailDto>.Failure("unauthorized", "User must be authenticated.");
        }

        var userId = currentUser.UserId.Value;
        var cabinet = await cabinetRepository.GetByIdWithComponentsAsync(cabinetId, cancellationToken);

        if (cabinet is null || !cabinet.IsOwnedBy(userId))
        {
            return ServiceResult<CabinetDetailDto>.Failure("not_found", "Cabinet not found.");
        }

        // Update basic properties
        if (request.Name != null)
        {
            cabinet.UpdateName(request.Name);
        }

        if (request.PositionX.HasValue || request.PositionY.HasValue)
        {
            cabinet.MoveTo(request.PositionX ?? cabinet.PositionX, request.PositionY ?? cabinet.PositionY);
        }

        if (request.RotationDegrees.HasValue)
        {
            cabinet.Rotate(request.RotationDegrees.Value);
        }

        // Update configuration and regenerate components if needed
        if (request.Configuration != null)
        {
            var ruleSet = await constructionRuleRepository.GetDefaultForUserAsync(userId, cancellationToken);
            if (ruleSet is null)
            {
                ruleSet = new ConstructionRule(userId, "Default System 32");
            }

            var configuration = new CabinetConfiguration(
                request.Configuration.WidthMm,
                request.Configuration.HeightMm,
                request.Configuration.DepthMm,
                request.Configuration.DoorCount,
                request.Configuration.DrawerCount,
                request.Configuration.DrawerHeightsMm,
                request.Configuration.ShelfCount,
                request.Configuration.HingeSide,
                request.Configuration.HasToeKick,
                request.Configuration.ToeKickHeightMm,
                request.Configuration.ToeKickDepthMm,
                request.Configuration.HasBackPanel,
                request.Configuration.MaterialCode,
                request.Configuration.BoardSpecificationId);

            cabinet.UpdateConfiguration(configuration);

            // Regenerate components
            cabinet.ClearComponents();
            var components = cabinetGenerator.GenerateComponents(cabinet, ruleSet);
            foreach (var component in components)
            {
                cabinet.AddComponent(component);
            }
        }

        await cabinetRepository.SaveChangesAsync(cancellationToken);

        return ServiceResult<CabinetDetailDto>.Success(MapToDetail(cabinet));
    }

    public async Task<ServiceResult> DeleteCabinetAsync(Guid cabinetId, CancellationToken cancellationToken = default)
    {
        if (!currentUser.IsAuthenticated || currentUser.UserId is null)
        {
            return ServiceResult.Failure("unauthorized", "User must be authenticated.");
        }

        var userId = currentUser.UserId.Value;
        var cabinet = await cabinetRepository.GetByIdAsync(cabinetId, cancellationToken);

        if (cabinet is null || !cabinet.IsOwnedBy(userId))
        {
            return ServiceResult.Failure("not_found", "Cabinet not found.");
        }

        await cabinetRepository.DeleteAsync(cabinet, cancellationToken);
        await cabinetRepository.SaveChangesAsync(cancellationToken);

        return ServiceResult.Success();
    }

    public async Task<ServiceResult<CabinetDetailDto>> GenerateComponentsAsync(Guid cabinetId, GenerateComponentsRequest request, CancellationToken cancellationToken = default)
    {
        if (!currentUser.IsAuthenticated || currentUser.UserId is null)
        {
            return ServiceResult<CabinetDetailDto>.Failure("unauthorized", "User must be authenticated.");
        }

        var userId = currentUser.UserId.Value;
        var cabinet = await cabinetRepository.GetByIdWithComponentsAsync(cabinetId, cancellationToken);

        if (cabinet is null || !cabinet.IsOwnedBy(userId))
        {
            return ServiceResult<CabinetDetailDto>.Failure("not_found", "Cabinet not found.");
        }

        var ruleSet = await constructionRuleRepository.GetByIdForOwnerAsync(request.ConstructionRuleId, userId, cancellationToken);
        if (ruleSet is null)
        {
            return ServiceResult<CabinetDetailDto>.Failure("not_found", "Construction rule not found.");
        }

        cabinet.ClearComponents();
        var components = cabinetGenerator.GenerateComponents(cabinet, ruleSet);
        foreach (var component in components)
        {
            cabinet.AddComponent(component);
        }

        await cabinetRepository.SaveChangesAsync(cancellationToken);

        return ServiceResult<CabinetDetailDto>.Success(MapToDetail(cabinet));
    }

    private static CabinetSummaryDto MapToSummary(Cabinet cabinet)
    {
        return new CabinetSummaryDto(
            cabinet.Id,
            cabinet.KitchenId,
            cabinet.Name,
            cabinet.Type,
            new CabinetConfigurationDto(
                cabinet.Configuration.WidthMm,
                cabinet.Configuration.HeightMm,
                cabinet.Configuration.DepthMm,
                cabinet.Configuration.DoorCount,
                cabinet.Configuration.DrawerCount,
                cabinet.Configuration.DrawerHeightsMm,
                cabinet.Configuration.ShelfCount,
                cabinet.Configuration.HingeSide,
                cabinet.Configuration.HasToeKick,
                cabinet.Configuration.ToeKickHeightMm,
                cabinet.Configuration.ToeKickDepthMm,
                cabinet.Configuration.HasBackPanel,
                cabinet.Configuration.MaterialCode,
                cabinet.Configuration.BoardSpecificationId),
            cabinet.PositionX,
            cabinet.PositionY,
            cabinet.RotationDegrees,
            cabinet.Components.Count,
            cabinet.CreatedAtUtc,
            cabinet.UpdatedAtUtc);
    }

    private static CabinetDetailDto MapToDetail(Cabinet cabinet)
    {
        return new CabinetDetailDto(
            cabinet.Id,
            cabinet.KitchenId,
            cabinet.Name,
            cabinet.Type,
            new CabinetConfigurationDto(
                cabinet.Configuration.WidthMm,
                cabinet.Configuration.HeightMm,
                cabinet.Configuration.DepthMm,
                cabinet.Configuration.DoorCount,
                cabinet.Configuration.DrawerCount,
                cabinet.Configuration.DrawerHeightsMm,
                cabinet.Configuration.ShelfCount,
                cabinet.Configuration.HingeSide,
                cabinet.Configuration.HasToeKick,
                cabinet.Configuration.ToeKickHeightMm,
                cabinet.Configuration.ToeKickDepthMm,
                cabinet.Configuration.HasBackPanel,
                cabinet.Configuration.MaterialCode,
                cabinet.Configuration.BoardSpecificationId),
            cabinet.PositionX,
            cabinet.PositionY,
            cabinet.RotationDegrees,
            cabinet.Components.Select(MapComponent).ToList(),
            cabinet.CreatedAtUtc,
            cabinet.UpdatedAtUtc);
    }

    private static CabinetComponentDto MapComponent(CabinetComponent component)
    {
        return new CabinetComponentDto(
            component.Id,
            component.CabinetId,
            component.Name,
            component.Type,
            component.WidthMm,
            component.HeightMm,
            component.DepthMm,
            component.Quantity,
            component.MaterialId,
            component.BoardSpecificationId,
            new MachiningInstructionsDto(
                component.Machining.DrillHoles.Select(MapDrillHole).ToList(),
                component.Machining.Edgebanding.Select(MapEdgebanding).ToList(),
                component.Machining.DadoCuts.Select(MapDadoCut).ToList(),
                component.Machining.Cutouts.Select(MapCutout).ToList()),
            component.GrainDirection);
    }

    private static DrillHoleDto MapDrillHole(DrillHole hole)
    {
        return new DrillHoleDto(hole.X, hole.Y, hole.DiameterMm, hole.DepthMm, hole.Side);
    }

    private static EdgebandingRequirementDto MapEdgebanding(EdgebandingRequirement edge)
    {
        return new EdgebandingRequirementDto(edge.Edge, edge.ThicknessMm, edge.MaterialCode, edge.Type);
    }

    private static DadoCutDto MapDadoCut(DadoCut dado)
    {
        return new DadoCutDto(dado.X, dado.Y, dado.WidthMm, dado.DepthMm, dado.LengthMm);
    }

    private static CutoutDto MapCutout(Cutout cutout)
    {
        return new CutoutDto(cutout.X, cutout.Y, cutout.WidthMm, cutout.HeightMm, cutout.CornerRadiusMm);
    }
}