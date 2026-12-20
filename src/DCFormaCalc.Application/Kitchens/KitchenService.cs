using DCFormaCalc.Application.Common.Interfaces;
using DCFormaCalc.Application.Common.Models;
using DCFormaCalc.Domain.Common;
using DCFormaCalc.Domain.Entities;

namespace DCFormaCalc.Application.Kitchens;

public sealed class KitchenService(
    ICurrentUserService currentUser,
    IKitchenRepository kitchenRepository,
    IProjectRepository projectRepository) : IKitchenService
{
    public async Task<ServiceResult<IReadOnlyList<KitchenSummaryDto>>> ListKitchensAsync(Guid projectId, CancellationToken cancellationToken = default)
    {
        if (!currentUser.IsAuthenticated || currentUser.UserId is null || currentUser.UserId == Guid.Empty)
        {
            return ServiceResult<IReadOnlyList<KitchenSummaryDto>>.Failure("unauthorized", "User must be authenticated.");
        }

        var userId = currentUser.UserId.Value;

        // Verify project ownership
        var project = await projectRepository.GetByIdForOwnerAsync(projectId, userId, cancellationToken);
        if (project is null)
        {
            return ServiceResult<IReadOnlyList<KitchenSummaryDto>>.Failure("not_found", "Project not found.");
        }

        var kitchens = await kitchenRepository.ListByProjectAsync(projectId, cancellationToken);
        var dtos = kitchens.Select(MapToSummaryDto).ToList();

        return ServiceResult<IReadOnlyList<KitchenSummaryDto>>.Success(dtos);
    }

    public async Task<ServiceResult<KitchenDetailDto>> GetKitchenAsync(Guid kitchenId, CancellationToken cancellationToken = default)
    {
        if (!currentUser.IsAuthenticated || currentUser.UserId is null || currentUser.UserId == Guid.Empty)
        {
            return ServiceResult<KitchenDetailDto>.Failure("unauthorized", "User must be authenticated.");
        }

        var userId = currentUser.UserId.Value;
        var kitchen = await kitchenRepository.GetByIdForOwnerAsync(kitchenId, userId, cancellationToken);

        if (kitchen is null)
        {
            return ServiceResult<KitchenDetailDto>.Failure("not_found", "Kitchen not found.");
        }

        return ServiceResult<KitchenDetailDto>.Success(MapToDetailDto(kitchen));
    }

    public async Task<ServiceResult<KitchenDetailDto>> CreateKitchenAsync(Guid projectId, CreateKitchenRequest request, CancellationToken cancellationToken = default)
    {
        if (!currentUser.IsAuthenticated || currentUser.UserId is null || currentUser.UserId == Guid.Empty)
        {
            return ServiceResult<KitchenDetailDto>.Failure("unauthorized", "User must be authenticated.");
        }

        var userId = currentUser.UserId.Value;

        // Verify project ownership
        var project = await projectRepository.GetByIdForOwnerAsync(projectId, userId, cancellationToken);
        if (project is null)
        {
            return ServiceResult<KitchenDetailDto>.Failure("not_found", "Project not found.");
        }

        try
        {
            var kitchen = new Kitchen(userId, projectId, request.Name, request.WidthMm, request.DepthMm, request.HeightMm);
            await kitchenRepository.AddAsync(kitchen, cancellationToken);
            await kitchenRepository.SaveChangesAsync(cancellationToken);

            return ServiceResult<KitchenDetailDto>.Success(MapToDetailDto(kitchen));
        }
        catch (DomainException ex)
        {
            return ServiceResult<KitchenDetailDto>.Failure("validation_error", ex.Message);
        }
    }

    public async Task<ServiceResult<KitchenDetailDto>> UpdateKitchenAsync(Guid kitchenId, UpdateKitchenRequest request, CancellationToken cancellationToken = default)
    {
        if (!currentUser.IsAuthenticated || currentUser.UserId is null || currentUser.UserId == Guid.Empty)
        {
            return ServiceResult<KitchenDetailDto>.Failure("unauthorized", "User must be authenticated.");
        }

        var userId = currentUser.UserId.Value;
        var kitchen = await kitchenRepository.GetByIdForOwnerAsync(kitchenId, userId, cancellationToken);

        if (kitchen is null)
        {
            return ServiceResult<KitchenDetailDto>.Failure("not_found", "Kitchen not found.");
        }

        try
        {
            if (request.Name is not null) kitchen.Rename(request.Name);
            if (request.WidthMm.HasValue || request.DepthMm.HasValue || request.HeightMm.HasValue)
            {
                kitchen.UpdateDimensions(
                    request.WidthMm ?? kitchen.WidthMm,
                    request.DepthMm ?? kitchen.DepthMm,
                    request.HeightMm ?? kitchen.HeightMm);
            }

            await kitchenRepository.UpdateAsync(kitchen, cancellationToken);
            await kitchenRepository.SaveChangesAsync(cancellationToken);

            return ServiceResult<KitchenDetailDto>.Success(MapToDetailDto(kitchen));
        }
        catch (DomainException ex)
        {
            return ServiceResult<KitchenDetailDto>.Failure("validation_error", ex.Message);
        }
    }

    public async Task<ServiceResult> DeleteKitchenAsync(Guid kitchenId, CancellationToken cancellationToken = default)
    {
        if (!currentUser.IsAuthenticated || currentUser.UserId is null || currentUser.UserId == Guid.Empty)
        {
            return ServiceResult.Failure("unauthorized", "User must be authenticated.");
        }

        var userId = currentUser.UserId.Value;
        var kitchen = await kitchenRepository.GetByIdForOwnerAsync(kitchenId, userId, cancellationToken);

        if (kitchen is null)
        {
            return ServiceResult.Failure("not_found", "Kitchen not found.");
        }

        await kitchenRepository.DeleteAsync(kitchen, cancellationToken);
        await kitchenRepository.SaveChangesAsync(cancellationToken);

        return ServiceResult.Success();
    }

    public async Task<ServiceResult<WallOpeningDto>> AddOpeningAsync(Guid kitchenId, AddOpeningRequest request, CancellationToken cancellationToken = default)
    {
        if (!currentUser.IsAuthenticated || currentUser.UserId is null || currentUser.UserId == Guid.Empty)
        {
            return ServiceResult<WallOpeningDto>.Failure("unauthorized", "User must be authenticated.");
        }

        var userId = currentUser.UserId.Value;
        var kitchen = await kitchenRepository.GetByIdForOwnerAsync(kitchenId, userId, cancellationToken);

        if (kitchen is null)
        {
            return ServiceResult<WallOpeningDto>.Failure("not_found", "Kitchen not found.");
        }

        var opening = new WallOpening(
            Guid.NewGuid(),
            request.Type,
            request.WallIndex,
            request.PositionMm,
            request.WidthMm,
            request.HeightMm,
            request.HeightFromFloorMm);

        kitchen.AddOpening(opening);

        try
        {
            await kitchenRepository.UpdateAsync(kitchen, cancellationToken);
            await kitchenRepository.SaveChangesAsync(cancellationToken);

            return ServiceResult<WallOpeningDto>.Success(MapOpeningToDto(opening));
        }
        catch (DomainException ex)
        {
            return ServiceResult<WallOpeningDto>.Failure("validation_error", ex.Message);
        }
    }

    public async Task<ServiceResult> RemoveOpeningAsync(Guid kitchenId, Guid openingId, CancellationToken cancellationToken = default)
    {
        if (!currentUser.IsAuthenticated || currentUser.UserId is null || currentUser.UserId == Guid.Empty)
        {
            return ServiceResult.Failure("unauthorized", "User must be authenticated.");
        }

        var userId = currentUser.UserId.Value;
        var kitchen = await kitchenRepository.GetByIdForOwnerAsync(kitchenId, userId, cancellationToken);

        if (kitchen is null)
        {
            return ServiceResult.Failure("not_found", "Kitchen not found.");
        }

        kitchen.RemoveOpening(openingId);
        await kitchenRepository.UpdateAsync(kitchen, cancellationToken);
        await kitchenRepository.SaveChangesAsync(cancellationToken);

        return ServiceResult.Success();
    }

    public async Task<ServiceResult> UpdateWallsAsync(Guid kitchenId, UpdateWallsRequest request, CancellationToken cancellationToken = default)
    {
        if (!currentUser.IsAuthenticated || currentUser.UserId is null || currentUser.UserId == Guid.Empty)
        {
            return ServiceResult.Failure("unauthorized", "User must be authenticated.");
        }

        var userId = currentUser.UserId.Value;
        var kitchen = await kitchenRepository.GetByIdForOwnerAsync(kitchenId, userId, cancellationToken);

        if (kitchen is null)
        {
            return ServiceResult.Failure("not_found", "Kitchen not found.");
        }

        var walls = request.Walls.Select(w => new WallSegment(
            w.Id,
            new Point2D(w.Start.X, w.Start.Y),
            new Point2D(w.End.X, w.End.Y),
            w.ThicknessMm)).ToList();

        kitchen.SetWalls(walls);
        await kitchenRepository.UpdateAsync(kitchen, cancellationToken);
        await kitchenRepository.SaveChangesAsync(cancellationToken);

        return ServiceResult.Success();
    }

    private static KitchenSummaryDto MapToSummaryDto(Kitchen kitchen)
    {
        return new KitchenSummaryDto(
            kitchen.Id,
            kitchen.ProjectId,
            kitchen.Name,
            kitchen.WidthMm,
            kitchen.DepthMm,
            kitchen.HeightMm,
            kitchen.PlinthHeightMm,
            kitchen.WorktopThicknessMm,
            kitchen.WorktopOverhangMm,
            kitchen.Walls.Count,
            kitchen.Openings.Count,
            kitchen.CreatedAtUtc,
            kitchen.UpdatedAtUtc);
    }

    private static KitchenDetailDto MapToDetailDto(Kitchen kitchen)
    {
        return new KitchenDetailDto(
            kitchen.Id,
            kitchen.ProjectId,
            kitchen.Name,
            kitchen.WidthMm,
            kitchen.DepthMm,
            kitchen.HeightMm,
            kitchen.PlinthHeightMm,
            kitchen.WorktopThicknessMm,
            kitchen.WorktopOverhangMm,
            kitchen.Walls.Select(MapWallToDto).ToList(),
            kitchen.Openings.Select(MapOpeningToDto).ToList(),
            kitchen.CreatedAtUtc,
            kitchen.UpdatedAtUtc);
    }

    private static WallSegmentDto MapWallToDto(WallSegment wall)
    {
        return new WallSegmentDto(
            wall.Id,
            new Point2DDto(wall.Start.X, wall.Start.Y),
            new Point2DDto(wall.End.X, wall.End.Y),
            wall.ThicknessMm,
            wall.LengthMm);
    }

    private static WallOpeningDto MapOpeningToDto(WallOpening opening)
    {
        return new WallOpeningDto(
            opening.Id,
            opening.Type,
            opening.WallIndex,
            opening.PositionMm,
            opening.WidthMm,
            opening.HeightMm,
            opening.HeightFromFloorMm);
    }
}