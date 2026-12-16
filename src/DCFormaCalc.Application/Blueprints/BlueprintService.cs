using DCFormaCalc.Application.Common.Interfaces;
using DCFormaCalc.Application.Common.Models;
using DCFormaCalc.Domain.Entities;

namespace DCFormaCalc.Application.Blueprints;

using DomainOpeningType = DCFormaCalc.Domain.Entities.OpeningType;
using DomainCabinetType = DCFormaCalc.Domain.Entities.CabinetType;

public sealed class BlueprintService(
    ICurrentUserService currentUser,
    IKitchenRepository kitchenRepository,
    ICabinetRepository cabinetRepository,
    IConstructionRuleRepository constructionRuleRepository) : IBlueprintService
{
    public async Task<ServiceResult<BlueprintDto>> GenerateAsync(Guid kitchenId, GenerateBlueprintRequest request, CancellationToken cancellationToken = default)
    {
        if (!currentUser.IsAuthenticated || currentUser.UserId is null)
        {
            return ServiceResult<BlueprintDto>.Failure("unauthorized", "User must be authenticated.");
        }

        var userId = currentUser.UserId.Value;
        var kitchen = await kitchenRepository.GetByIdForOwnerAsync(kitchenId, userId, cancellationToken);

        if (kitchen is null)
        {
            return ServiceResult<BlueprintDto>.Failure("not_found", "Kitchen not found.");
        }

        var cabinets = await cabinetRepository.ListByKitchenAsync(kitchenId, cancellationToken);
        var ruleSet = await constructionRuleRepository.GetDefaultForUserAsync(userId, cancellationToken);

        var blueprint = BuildBlueprint(kitchen, cabinets, ruleSet);
        return ServiceResult<BlueprintDto>.Success(blueprint);
    }

    public async Task<ServiceResult<string>> GenerateSvgAsync(Guid kitchenId, CancellationToken cancellationToken = default)
    {
        if (!currentUser.IsAuthenticated || currentUser.UserId is null)
        {
            return ServiceResult<string>.Failure("unauthorized", "User must be authenticated.");
        }

        var userId = currentUser.UserId.Value;
        var kitchen = await kitchenRepository.GetByIdForOwnerAsync(kitchenId, userId, cancellationToken);

        if (kitchen is null)
        {
            return ServiceResult<string>.Failure("not_found", "Kitchen not found.");
        }

        var cabinets = await cabinetRepository.ListByKitchenAsync(kitchenId, cancellationToken);
        var ruleSet = await constructionRuleRepository.GetDefaultForUserAsync(userId, cancellationToken);

        var blueprint = BuildBlueprint(kitchen, cabinets, ruleSet);
        var svg = GenerateSvg(blueprint);
        
        return ServiceResult<string>.Success(svg);
    }

    public async Task<ServiceResult<string>> GenerateThreeJsSceneAsync(Guid kitchenId, CancellationToken cancellationToken = default)
    {
        if (!currentUser.IsAuthenticated || currentUser.UserId is null)
        {
            return ServiceResult<string>.Failure("unauthorized", "User must be authenticated.");
        }

        var userId = currentUser.UserId.Value;
        var kitchen = await kitchenRepository.GetByIdForOwnerAsync(kitchenId, userId, cancellationToken);

        if (kitchen is null)
        {
            return ServiceResult<string>.Failure("not_found", "Kitchen not found.");
        }

        var cabinets = await cabinetRepository.ListByKitchenAsync(kitchenId, cancellationToken);
        var ruleSet = await constructionRuleRepository.GetDefaultForUserAsync(userId, cancellationToken);

        var blueprint = BuildBlueprint(kitchen, cabinets, ruleSet);
        var sceneJson = GenerateThreeJsScene(blueprint);
        
        return ServiceResult<string>.Success(sceneJson);
    }

    private static BlueprintDto BuildBlueprint(Kitchen kitchen, IReadOnlyList<Cabinet> cabinets, ConstructionRule? ruleSet)
    {
        var wallDtos = kitchen.Walls.Select(w => new WallSegmentDto(
            w.Id,
            w.Start.X,
            w.Start.Y,
            w.End.X,
            w.End.Y,
            w.ThicknessMm)).ToList();

        var openingDtos = kitchen.Openings.Select(o => new WallOpeningDto(
            o.Id,
            (OpeningType)(int)o.Type,
            o.WallIndex,
            o.PositionMm,
            o.WidthMm,
            o.HeightMm,
            o.HeightFromFloorMm)).ToList();

        var cabinetDtos = cabinets.Select(c => new CabinetLayoutDto(
            c.Id,
            c.Name,
            (CabinetType)(int)c.Type,
            c.PositionX,
            c.PositionY,
            c.Configuration.WidthMm,
            c.Configuration.DepthMm,
            c.RotationDegrees)).ToList();

        var dimensions = GenerateDimensions(kitchen, cabinets, ruleSet);

        return new BlueprintDto(
            kitchen.Id,
            kitchen.Name,
            kitchen.WidthMm,
            kitchen.DepthMm,
            kitchen.HeightMm,
            wallDtos,
            openingDtos,
            cabinetDtos,
            dimensions);
    }

    private static IReadOnlyList<DimensionLineDto> GenerateDimensions(Kitchen kitchen, IReadOnlyList<Cabinet> cabinets, ConstructionRule? ruleSet)
    {
        var dimensions = new List<DimensionLineDto>();
        int offset = 50; // mm from wall for dimension lines

        // Overall room dimensions
        dimensions.Add(new DimensionLineDto(
            0, -offset, kitchen.WidthMm, -offset,
            $"{kitchen.WidthMm} mm", DimensionType.Overall));

        dimensions.Add(new DimensionLineDto(
            -offset, 0, -offset, kitchen.DepthMm,
            $"{kitchen.DepthMm} mm", DimensionType.Overall));

        // Wall dimensions
        for (int i = 0; i < kitchen.Walls.Count; i++)
        {
            var wall = kitchen.Walls[i];
            int length = wall.LengthMm;
            if (length > 0)
            {
                // Add wall length dimension
                dimensions.Add(new DimensionLineDto(
                    wall.Start.X, wall.Start.Y - offset,
                    wall.End.X, wall.End.Y - offset,
                    $"{length} mm", DimensionType.Wall));
            }
        }

        // Opening dimensions
        foreach (var opening in kitchen.Openings)
        {
            if (opening.WallIndex >= 0 && opening.WallIndex < kitchen.Walls.Count)
            {
                var wall = kitchen.Walls[opening.WallIndex];
                dimensions.Add(new DimensionLineDto(
                    wall.Start.X + opening.PositionMm, wall.Start.Y - offset * 2,
                    wall.Start.X + opening.PositionMm + opening.WidthMm, wall.Start.Y - offset * 2,
                    $"{opening.WidthMm} mm {opening.Type}", DimensionType.Opening));
            }
        }

        // Cabinet dimensions
        foreach (var cabinet in cabinets)
        {
            dimensions.Add(new DimensionLineDto(
                cabinet.PositionX, cabinet.PositionY - offset,
                cabinet.PositionX + cabinet.Configuration.WidthMm, cabinet.PositionY - offset,
                $"{cabinet.Configuration.WidthMm} mm", DimensionType.Cabinet));

            dimensions.Add(new DimensionLineDto(
                cabinet.PositionX - offset, cabinet.PositionY,
                cabinet.PositionX - offset, cabinet.PositionY + cabinet.Configuration.DepthMm,
                $"{cabinet.Configuration.DepthMm} mm", DimensionType.Cabinet));
        }

        return dimensions;
    }

    private static string GenerateSvg(BlueprintDto blueprint)
    {
        var svg = new System.Text.StringBuilder();
        double scale = 0.5; // Scale factor for SVG
        int margin = 100;
        
        int width = (int)(blueprint.RoomWidthMm * scale) + 2 * margin;
        int height = (int)(blueprint.RoomDepthMm * scale) + 2 * margin;

        svg.AppendLine($$"""
            <svg width="{{width}}" height="{{height}}" xmlns="http://www.w3.org/2000/svg" viewBox="0 0 {{width}} {{height}}">
                <rect width="100%" height="100%" fill="#fafafa"/>
                <g transform="translate({{margin}}, {{margin}})">
        """);

        // Draw walls
        foreach (var wall in blueprint.Walls)
        {
            double x1 = wall.StartX * scale;
            double y1 = wall.StartY * scale;
            double x2 = wall.EndX * scale;
            double y2 = wall.EndY * scale;
            double thickness = wall.ThicknessMm * scale;

            svg.AppendLine($$"""
                <line x1="{{x1}}" y1="{{y1}}" x2="{{x2}}" y2="{{y2}}" stroke="#333" stroke-width="{{thickness}}" stroke-linecap="round"/>
            """);
        }

        // Draw openings
        foreach (var opening in blueprint.Openings)
        {
            if (opening.WallIndex >= 0 && opening.WallIndex < blueprint.Walls.Count)
            {
                var wall = blueprint.Walls[opening.WallIndex];
                double wallAngle = Math.Atan2(wall.EndY - wall.StartY, wall.EndX - wall.StartX);
                double startX = wall.StartX + opening.PositionMm;
                double startY = wall.StartY;
                
                // Calculate opening position along wall
                double x1 = (startX + Math.Cos(wallAngle) * opening.PositionMm) * scale;
                double y1 = (startY + Math.Sin(wallAngle) * opening.PositionMm) * scale;
                double x2 = (startX + Math.Cos(wallAngle) * (opening.PositionMm + opening.WidthMm)) * scale;
                double y2 = (startY + Math.Sin(wallAngle) * (opening.PositionMm + opening.WidthMm)) * scale;

                string color = opening.Type switch
                {
                    OpeningType.Door => "#e74c3c",
                    OpeningType.Window => "#3498db",
                    OpeningType.Appliance => "#f39c12",
                    _ => "#95a5a6"
                };

                svg.AppendLine($$"""
                    <line x1="{{x1}}" y1="{{y1}}" x2="{{x2}}" y2="{{y2}}" stroke="{{color}}" stroke-width="3" stroke-dasharray="5,5"/>
                """);
            }
        }

        // Draw cabinets
        foreach (var cabinet in blueprint.Cabinets)
        {
            double x = cabinet.X * scale;
            double y = cabinet.Y * scale;
            double w = cabinet.WidthMm * scale;
            double d = cabinet.DepthMm * scale;
            double rotation = cabinet.RotationDegrees * Math.PI / 180;

            string fill = cabinet.Type switch
            {
                CabinetType.Base => "#8b7355",
                CabinetType.Wall => "#d4a574",
                CabinetType.Tall => "#5d4e37",
                CabinetType.Corner => "#a0522d",
                _ => "#95a5a6"
            };

            if (rotation == 0)
            {
                svg.AppendLine($$"""
                    <rect x="{{x}}" y="{{y}}" width="{{w}}" height="{{d}}" fill="{{fill}}" stroke="#333" stroke-width="1" opacity="0.8"/>
                    <text x="{{x + w/2}}" y="{{y + d/2}}" text-anchor="middle" dominant-baseline="middle" font-size="10" fill="#333">{{cabinet.Name}}</text>
                """);
            }
            else
            {
                double cx = x + w / 2;
                double cy = y + d / 2;
                svg.AppendLine($$"""
                    <g transform="rotate({{cabinet.RotationDegrees}} {{cx}} {{cy}})">
                        <rect x="{{x}}" y="{{y}}" width="{{w}}" height="{{d}}" fill="{{fill}}" stroke="#333" stroke-width="1" opacity="0.8"/>
                        <text x="{{cx}}" y="{{cy}}" text-anchor="middle" dominant-baseline="middle" font-size="10" fill="#333">{{cabinet.Name}}</text>
                    </g>
                """);
            }
        }

        // Draw dimensions
        foreach (var dim in blueprint.Dimensions)
        {
            double x1 = dim.StartX * scale;
            double y1 = dim.StartY * scale;
            double x2 = dim.EndX * scale;
            double y2 = dim.EndY * scale;

            svg.AppendLine($$"""
                <line x1="{{x1}}" y1="{{y1}}" x2="{{x2}}" y2="{{y2}}" stroke="#999" stroke-width="0.5" stroke-dasharray="2,2"/>
                <line x1="{{x1}}" y1="{{y1}}" x2="{{x1}}" y2="{{y1 - 5}}" stroke="#999" stroke-width="0.5"/>
                <line x1="{{x2}}" y1="{{y2}}" x2="{{x2}}" y2="{{y2 - 5}}" stroke="#999" stroke-width="0.5"/>
                <text x="{{(x1 + x2) / 2}}" y="{{(y1 + y2) / 2 - 8}}" text-anchor="middle" font-size="8" fill="#666">{{dim.Label}}</text>
            """);
        }

        svg.AppendLine("""
                </g>
            </svg>
        """);

        return svg.ToString();
    }

    private static string GenerateThreeJsScene(BlueprintDto blueprint)
    {
        // Generate a Three.js scene JSON that can be loaded by the mobile app's HybridWebView
        var geometries = new List<object>();
        var materials = new List<object>();
        var objects = new List<object>();

        // Room floor
        string floorGeomId = Guid.NewGuid().ToString();
        string floorMatId = Guid.NewGuid().ToString();
        
        geometries.Add(new
        {
            uuid = floorGeomId,
            type = "PlaneGeometry",
            data = new { width = blueprint.RoomWidthMm, height = blueprint.RoomDepthMm }
        });
        materials.Add(new
        {
            uuid = floorMatId,
            type = "MeshStandardMaterial",
            color = 0xE8E8E8,
            roughness = 0.8,
            metalness = 0.1
        });
        objects.Add(new
        {
            uuid = Guid.NewGuid().ToString(),
            type = "Mesh",
            geometry = floorGeomId,
            material = floorMatId,
            position = new { x = blueprint.RoomWidthMm / 2.0, y = blueprint.RoomDepthMm / 2.0, z = 0 },
            rotation = new { x = -Math.PI / 2, y = 0, z = 0 }
        });

        // Walls
        for (int i = 0; i < blueprint.Walls.Count; i++)
        {
            var wall = blueprint.Walls[i];
            double length = Math.Sqrt(Math.Pow(wall.EndX - wall.StartX, 2) + Math.Pow(wall.EndY - wall.StartY, 2));
            double angle = Math.Atan2(wall.EndY - wall.StartY, wall.EndX - wall.StartX);
            
            var wallGeomId = Guid.NewGuid().ToString();
            var wallMatId = Guid.NewGuid().ToString();
            
            geometries.Add(new
            {
                uuid = wallGeomId,
                type = "BoxGeometry",
                data = new { width = length, height = blueprint.RoomHeightMm, depth = wall.ThicknessMm }
            });
            materials.Add(new
            {
                uuid = wallMatId,
                type = "MeshStandardMaterial",
                color = 0xFFFFFF,
                roughness = 0.9,
                metalness = 0.0
            });
            objects.Add(new
            {
                uuid = Guid.NewGuid().ToString(),
                type = "Mesh",
                geometry = wallGeomId,
                material = wallMatId,
                position = new { x = (wall.StartX + wall.EndX) / 2.0, y = (wall.StartY + wall.EndY) / 2.0, z = blueprint.RoomHeightMm / 2.0 },
                rotation = new { x = 0, y = 0, z = angle }
            });
        }

        // Cabinets
        for (int i = 0; i < blueprint.Cabinets.Count; i++)
        {
            var cabinet = blueprint.Cabinets[i];
            var cabGeomId = Guid.NewGuid().ToString();
            var cabMatId = Guid.NewGuid().ToString();
            
            int color = cabinet.Type switch
            {
                CabinetType.Base => 0x8B7355,
                CabinetType.Wall => 0xD4A574,
                CabinetType.Tall => 0x5D4E37,
                CabinetType.Corner => 0xA0522D,
                _ => 0x95A5A6
            };

            geometries.Add(new
            {
                uuid = cabGeomId,
                type = "BoxGeometry",
                data = new { width = cabinet.WidthMm, height = cabinet.Type == CabinetType.Wall ? 720 : 2100, depth = cabinet.DepthMm }
            });
            materials.Add(new
            {
                uuid = cabMatId,
                type = "MeshStandardMaterial",
                color = color,
                roughness = 0.7,
                metalness = 0.1,
                transparent = true,
                opacity = 0.9
            });
            objects.Add(new
            {
                uuid = Guid.NewGuid().ToString(),
                type = "Mesh",
                geometry = cabGeomId,
                material = cabMatId,
                position = new { x = cabinet.X + cabinet.WidthMm / 2.0, y = cabinet.Y + cabinet.DepthMm / 2.0, z = cabinet.Type == CabinetType.Wall ? 1400 + 360 : 1050 },
                rotation = new { x = 0, y = 0, z = cabinet.RotationDegrees * Math.PI / 180 }
            });
        }

        var result = new
        {
            metadata = new
            {
                version = 1,
                type = "Object3D",
                generator = "DCFormaCalc Blueprint Generator",
                roomWidth = blueprint.RoomWidthMm,
                roomDepth = blueprint.RoomDepthMm,
                roomHeight = blueprint.RoomHeightMm
            },
            geometries = geometries,
            materials = materials,
            objects = objects
        };

        return System.Text.Json.JsonSerializer.Serialize(result, new System.Text.Json.JsonSerializerOptions { WriteIndented = true });
    }
}