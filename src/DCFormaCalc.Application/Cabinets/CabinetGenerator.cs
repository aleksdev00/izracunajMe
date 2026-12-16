using DCFormaCalc.Application.Common.Models;
using DCFormaCalc.Domain.Common;
using DCFormaCalc.Domain.Entities;

namespace DCFormaCalc.Application.Cabinets;

/// <summary>
/// Parametric cabinet generator - creates cabinets and their components based on configuration and construction rules.
/// Supports Base, Wall, Tall, and Corner cabinet types with System 32 dowel/cam joinery as default.
/// </summary>
public sealed class CabinetGenerator : ICabinetGenerator
{
    public Cabinet Generate(CabinetType type, CabinetConfiguration configuration, ConstructionRule ruleSet)
    {
        // Validate configuration against rule set constraints
        ValidateConfiguration(configuration, ruleSet);

        // Generate a name based on naming convention
        string name = GenerateCabinetName(type, configuration, ruleSet);

        // Cabinet is created by the caller (service layer) with kitchen context
        // This method just validates and prepares the configuration
        return new Cabinet(Guid.Empty, Guid.Empty, name, type, configuration, 0, 0, 0);
    }

    public IReadOnlyList<CabinetComponent> GenerateComponents(Cabinet cabinet, ConstructionRule ruleSet)
    {
        var components = new List<CabinetComponent>();

        switch (cabinet.Type)
        {
            case CabinetType.Base:
                components.AddRange(GenerateBaseComponents(cabinet, ruleSet));
                break;
            case CabinetType.Wall:
                components.AddRange(GenerateWallComponents(cabinet, ruleSet));
                break;
            case CabinetType.Tall:
                components.AddRange(GenerateTallComponents(cabinet, ruleSet));
                break;
            case CabinetType.Corner:
                components.AddRange(GenerateCornerComponents(cabinet, ruleSet));
                break;
        }

        return components;
    }

    public CabinetComponent GenerateComponent(Cabinet cabinet, ComponentType type, ConstructionRule ruleSet, int index = 0)
    {
        // Delegate to the full generation and filter
        var all = GenerateComponents(cabinet, ruleSet);
        return all.FirstOrDefault(c => c.Type == type) ?? throw new InvalidOperationException($"Component type {type} not found in cabinet {cabinet.Name}");
    }

    private void ValidateConfiguration(CabinetConfiguration config, ConstructionRule ruleSet)
    {
        if (config.WidthMm <= 0 || config.HeightMm <= 0 || config.DepthMm <= 0)
        {
            throw new DomainException("Cabinet dimensions must be positive.");
        }

        if (config.DoorCount < 0 || config.DrawerCount < 0)
        {
            throw new DomainException("Door and drawer counts cannot be negative.");
        }

        if (config.DrawerCount > 0 && config.DrawerHeightsMm.Length != config.DrawerCount)
        {
            throw new DomainException("Drawer heights array must match drawer count.");
        }

        int totalDrawerHeight = config.DrawerHeightsMm.Sum();
        int availableHeight = config.HeightMm - (config.HasToeKick ? config.ToeKickHeightMm : 0);
        
        if (totalDrawerHeight > availableHeight)
        {
            throw new DomainException("Total drawer height exceeds cabinet height.");
        }
    }
    
    private EdgebandingEdge GetVisibleEdge(bool isLeft)
    {
        return isLeft ? EdgebandingEdge.Right : EdgebandingEdge.Left;
    }

    private string GenerateCabinetName(CabinetType type, CabinetConfiguration config, ConstructionRule ruleSet)
    {
        string typePrefix = type switch
        {
            CabinetType.Base => "B",
            CabinetType.Wall => "W",
            CabinetType.Tall => "T",
            CabinetType.Corner => "C",
            _ => "X"
        };

        return ruleSet.CabinetCodeFormat
            .Replace("{type}", typePrefix)
            .Replace("{width}", config.WidthMm.ToString())
            .Replace("{height}", config.HeightMm.ToString())
            .Replace("{depth}", config.DepthMm.ToString());
    }

    #region Base Cabinet Generation

    private IEnumerable<CabinetComponent> GenerateBaseComponents(Cabinet cabinet, ConstructionRule ruleSet)
    {
        var config = cabinet.Configuration;
        int boardThickness = ruleSet.DefaultBoardThicknessMm;
        int backThickness = ruleSet.BackPanelThicknessMm;
        int toeKickHeight = config.HasToeKick ? config.ToeKickHeightMm : 0;
        int toeKickDepth = config.HasToeKick ? config.ToeKickDepthMm : 0;
        int carcassHeight = config.HeightMm - toeKickHeight;
        int carcassDepth = config.DepthMm - toeKickDepth;

        // 1. Left Side Panel
        yield return CreateSidePanel(
            cabinet, ComponentType.SideLeft,
            widthMm: boardThickness,
            heightMm: carcassHeight,
            depthMm: carcassDepth,
            isLeft: true,
            ruleSet);

        // 2. Right Side Panel
        yield return CreateSidePanel(
            cabinet, ComponentType.SideRight,
            widthMm: boardThickness,
            heightMm: carcassHeight,
            depthMm: carcassDepth,
            isLeft: false,
            ruleSet);

        // 3. Bottom Panel
        yield return CreateBottomPanel(cabinet, config.WidthMm, carcassDepth, ruleSet);

        // 4. Top Panel (stretchers or full top)
        if (config.DrawerCount == 0 && config.DoorCount > 0)
        {
            // Full top for door-only base cabinets
            yield return CreateTopPanel(cabinet, config.WidthMm, carcassDepth, ruleSet);
        }
        else
        {
            // Stretchers for drawer cabinets
            yield return CreateTopStretcher(cabinet, config.WidthMm, carcassDepth, ruleSet);
        }

        // 5. Back Panel
        if (config.HasBackPanel)
        {
            yield return CreateBackPanel(cabinet, config.WidthMm, carcassHeight, ruleSet);
        }

        // 6. Shelves
        for (int i = 0; i < config.ShelfCount; i++)
        {
            yield return CreateShelf(cabinet, config.WidthMm, carcassDepth, i, config.ShelfCount, ruleSet);
        }

        // 7. Toe Kick
        if (config.HasToeKick)
        {
            yield return CreateToeKick(cabinet, config.WidthMm, toeKickHeight, toeKickDepth, ruleSet);
        }

        // 8. Doors
        for (int i = 0; i < config.DoorCount; i++)
        {
            yield return CreateDoor(cabinet, config, i, carcassHeight, ruleSet);
        }

        // 9. Drawers
        for (int i = 0; i < config.DrawerCount; i++)
        {
            yield return CreateDrawer(cabinet, config, i, ruleSet);
        }
    }

    private CabinetComponent CreateSidePanel(
        Cabinet cabinet, ComponentType type,
        int widthMm, int heightMm, int depthMm,
        bool isLeft, ConstructionRule ruleSet)
    {
        var machining = GenerateSidePanelMachining(cabinet, heightMm, depthMm, isLeft, ruleSet);
        var edgebanding = GenerateSidePanelEdgebanding(isLeft, ruleSet);

        return new CabinetComponent(
            cabinet.OwnerUserId,
            cabinet.Id,
            $"{cabinet.Name}-{type}",
            type,
            widthMm,
            heightMm,
            depthMm,
            1,
            cabinet.Configuration.MaterialCode != null ? Guid.NewGuid() : Guid.Empty, // MaterialId placeholder
            cabinet.Configuration.BoardSpecificationId ?? Guid.Empty,
            new MachiningInstructions(machining.DrillHoles, edgebanding, machining.DadoCuts, machining.Cutouts),
            "height");
    }

    private (IReadOnlyList<DrillHole> DrillHoles, IReadOnlyList<EdgebandingRequirement> Edgebanding, IReadOnlyList<DadoCut> DadoCuts, IReadOnlyList<Cutout> Cutouts)
        GenerateSidePanelMachining(Cabinet cabinet, int heightMm, int depthMm, bool isLeft, ConstructionRule ruleSet)
    {
        var holes = new List<DrillHole>();
        var edgebanding = new List<EdgebandingRequirement>();
        var dados = new List<DadoCut>();
        var cutouts = new List<Cutout>();

        // System 32 hole pattern for shelf pins
        int shelfPinDiameter = 5; // Standard 5mm shelf pins
        int firstHole = ruleSet.FirstHoleFromBottomMm;
        int rowSpacing = ruleSet.RowSpacingMm;
        int holeDepth = ruleSet.HoleDepthMm;
        int boardThickness = ruleSet.DefaultBoardThicknessMm;

        // Drill holes on inner face (Back side for side panels)
        for (int y = firstHole; y <= heightMm - ruleSet.FirstHoleFromTopMm; y += rowSpacing)
        {
            // Two rows: front (37mm from front) and back (37mm from back)
            holes.Add(new DrillHole(37, y, shelfPinDiameter, holeDepth, DrillSide.Back));
            holes.Add(new DrillHole(depthMm - 37, y, shelfPinDiameter, holeDepth, DrillSide.Back));
        }

        // Dado for bottom panel (bottom edge)
        dados.Add(new DadoCut(0, 0, boardThickness, boardThickness / 2, depthMm));

        // Dado for back panel (back edge)
        dados.Add(new DadoCut(0, 0, ruleSet.BackPanelThicknessMm, depthMm, boardThickness));

        // Dado for top stretcher/top panel (top edge)
        dados.Add(new DadoCut(0, heightMm - boardThickness, boardThickness, boardThickness / 2, depthMm));

        // Edgebanding on visible edge (left edge for left panel, right edge for right panel)
        var visibleEdge = GetVisibleEdge(isLeft);
        edgebanding.Add(new EdgebandingRequirement(visibleEdge, ruleSet.EdgeBandThicknessMm, "PVC", EdgebandingType.PVC));
        // Also add top and bottom edgebanding
        edgebanding.Add(new EdgebandingRequirement(EdgebandingEdge.Top, ruleSet.EdgeBandThicknessMm, "PVC", EdgebandingType.PVC));
        edgebanding.Add(new EdgebandingRequirement(EdgebandingEdge.Bottom, ruleSet.EdgeBandThicknessMm, "PVC", EdgebandingType.PVC));

        return (holes, edgebanding, dados, cutouts);
    }

    private IReadOnlyList<EdgebandingRequirement> GenerateSidePanelEdgebanding(bool isLeft, ConstructionRule ruleSet)
    {
        var visibleEdge = GetVisibleEdge(isLeft);
        return new List<EdgebandingRequirement>
        {
            new(visibleEdge, ruleSet.EdgeBandThicknessMm, "PVC", EdgebandingType.PVC),
            new(EdgebandingEdge.Top, ruleSet.EdgeBandThicknessMm, "PVC", EdgebandingType.PVC),
            new(EdgebandingEdge.Bottom, ruleSet.EdgeBandThicknessMm, "PVC", EdgebandingType.PVC)
        };
    }

    private CabinetComponent CreateBottomPanel(Cabinet cabinet, int widthMm, int depthMm, ConstructionRule ruleSet)
    {
        int boardThickness = ruleSet.DefaultBoardThicknessMm;
        var machining = new MachiningInstructions(
            new List<DrillHole>(),
            new List<EdgebandingRequirement>
            {
                new(EdgebandingEdge.Bottom, ruleSet.EdgeBandThicknessMm, "PVC", EdgebandingType.PVC)
            },
            new List<DadoCut>
            {
                // Dados for side panels
                new(0, 0, boardThickness, boardThickness / 2, depthMm),
                new(widthMm - boardThickness, 0, boardThickness, boardThickness / 2, depthMm)
            },
            new List<Cutout>());

        return new CabinetComponent(
            cabinet.OwnerUserId,
            cabinet.Id,
            $"{cabinet.Name}-{ComponentType.Bottom}",
            ComponentType.Bottom,
            widthMm - 2 * boardThickness,
            boardThickness,
            depthMm,
            1,
            cabinet.Configuration.MaterialCode != null ? Guid.NewGuid() : Guid.Empty,
            cabinet.Configuration.BoardSpecificationId ?? Guid.Empty,
            machining,
            "width");
    }

    private CabinetComponent CreateTopPanel(Cabinet cabinet, int widthMm, int depthMm, ConstructionRule ruleSet)
    {
        int boardThickness = ruleSet.DefaultBoardThicknessMm;
        var machining = new MachiningInstructions(
            new List<DrillHole>(),
            new List<EdgebandingRequirement>
            {
                new(EdgebandingEdge.Bottom, ruleSet.EdgeBandThicknessMm, "PVC", EdgebandingType.PVC)
            },
            new List<DadoCut>
            {
                new(0, 0, boardThickness, boardThickness / 2, depthMm),
                new(widthMm - boardThickness, 0, boardThickness, boardThickness / 2, depthMm)
            },
            new List<Cutout>());

        return new CabinetComponent(
            cabinet.OwnerUserId,
            cabinet.Id,
            $"{cabinet.Name}-{ComponentType.Top}",
            ComponentType.Top,
            widthMm - 2 * boardThickness,
            boardThickness,
            depthMm,
            1,
            cabinet.Configuration.MaterialCode != null ? Guid.NewGuid() : Guid.Empty,
            cabinet.Configuration.BoardSpecificationId ?? Guid.Empty,
            machining,
            "width");
    }

    private CabinetComponent CreateTopStretcher(Cabinet cabinet, int widthMm, int depthMm, ConstructionRule ruleSet)
    {
        int boardThickness = ruleSet.DefaultBoardThicknessMm;
        int stretcherWidth = 70; // Standard stretcher width
        var machining = new MachiningInstructions(
            new List<DrillHole>(),
            new List<EdgebandingRequirement>(),
            new List<DadoCut>
            {
                new(0, 0, boardThickness, boardThickness / 2, stretcherWidth),
                new(widthMm - boardThickness, 0, boardThickness, boardThickness / 2, stretcherWidth)
            },
            new List<Cutout>());

        return new CabinetComponent(
            cabinet.OwnerUserId,
            cabinet.Id,
            $"{cabinet.Name}-{ComponentType.Top}",
            ComponentType.Top,
            widthMm - 2 * boardThickness,
            boardThickness,
            stretcherWidth,
            2, // Front and back stretchers
            cabinet.Configuration.MaterialCode != null ? Guid.NewGuid() : Guid.Empty,
            cabinet.Configuration.BoardSpecificationId ?? Guid.Empty,
            machining,
            "width");
    }

    private CabinetComponent CreateBackPanel(Cabinet cabinet, int widthMm, int heightMm, ConstructionRule ruleSet)
    {
        int backThickness = ruleSet.BackPanelThicknessMm;
        var machining = new MachiningInstructions(
            new List<DrillHole>(),
            new List<EdgebandingRequirement>(),
            new List<DadoCut>(),
            new List<Cutout>());

        return new CabinetComponent(
            cabinet.OwnerUserId,
            cabinet.Id,
            $"{cabinet.Name}-{ComponentType.Back}",
            ComponentType.Back,
            widthMm,
            heightMm,
            backThickness,
            1,
            cabinet.Configuration.MaterialCode != null ? Guid.NewGuid() : Guid.Empty,
            cabinet.Configuration.BoardSpecificationId ?? Guid.Empty,
            machining,
            "height");
    }

    private CabinetComponent CreateShelf(Cabinet cabinet, int widthMm, int depthMm, int shelfIndex, int totalShelves, ConstructionRule ruleSet)
    {
        int boardThickness = ruleSet.DefaultBoardThicknessMm;
        var machining = new MachiningInstructions(
            new List<DrillHole>(),
            new List<EdgebandingRequirement>
            {
                new(EdgebandingEdge.Bottom, ruleSet.EdgeBandThicknessMm, "PVC", EdgebandingType.PVC)
            },
            new List<DadoCut>(),
            new List<Cutout>());

        return new CabinetComponent(
            cabinet.OwnerUserId,
            cabinet.Id,
            $"{cabinet.Name}-{ComponentType.Shelf}{shelfIndex + 1:D2}",
            ComponentType.Shelf,
            widthMm - 2 * boardThickness,
            boardThickness,
            depthMm,
            1,
            cabinet.Configuration.MaterialCode != null ? Guid.NewGuid() : Guid.Empty,
            cabinet.Configuration.BoardSpecificationId ?? Guid.Empty,
            machining,
            "width");
    }

    private CabinetComponent CreateToeKick(Cabinet cabinet, int widthMm, int heightMm, int depthMm, ConstructionRule ruleSet)
    {
        int boardThickness = ruleSet.DefaultBoardThicknessMm;
        var machining = new MachiningInstructions(
            new List<DrillHole>(),
            new List<EdgebandingRequirement>
            {
                new(EdgebandingEdge.Bottom, ruleSet.EdgeBandThicknessMm, "PVC", EdgebandingType.PVC)
            },
            new List<DadoCut>(),
            new List<Cutout>());

        return new CabinetComponent(
            cabinet.OwnerUserId,
            cabinet.Id,
            $"{cabinet.Name}-{ComponentType.ToeKick}",
            ComponentType.ToeKick,
            widthMm,
            heightMm,
            depthMm,
            1,
            cabinet.Configuration.MaterialCode != null ? Guid.NewGuid() : Guid.Empty,
            cabinet.Configuration.BoardSpecificationId ?? Guid.Empty,
            machining,
            "height");
    }

    private CabinetComponent CreateDoor(Cabinet cabinet, CabinetConfiguration config, int doorIndex, int carcassHeight, ConstructionRule ruleSet)
    {
        int boardThickness = ruleSet.DefaultBoardThicknessMm;
        int doorWidth = config.WidthMm / config.DoorCount;
        int doorHeight = carcassHeight - ruleSet.DoorGapMm * 2; // Gap top and bottom

        var edgebanding = new List<EdgebandingRequirement>
        {
            new(EdgebandingEdge.Top, ruleSet.EdgeBandThicknessMm, "PVC", EdgebandingType.PVC),
            new(EdgebandingEdge.Bottom, ruleSet.EdgeBandThicknessMm, "PVC", EdgebandingType.PVC),
            new(EdgebandingEdge.Left, ruleSet.EdgeBandThicknessMm, "PVC", EdgebandingType.PVC),
            new(EdgebandingEdge.Right, ruleSet.EdgeBandThicknessMm, "PVC", EdgebandingType.PVC)
        };

        var machining = new MachiningInstructions(
            new List<DrillHole>(), // Hinge holes added by hinge machine
            edgebanding,
            new List<DadoCut>(),
            new List<Cutout>());

        return new CabinetComponent(
            cabinet.OwnerUserId,
            cabinet.Id,
            $"{cabinet.Name}-{ComponentType.Door}{doorIndex + 1:D2}",
            ComponentType.Door,
            doorWidth,
            doorHeight,
            boardThickness,
            1,
            cabinet.Configuration.MaterialCode != null ? Guid.NewGuid() : Guid.Empty,
            cabinet.Configuration.BoardSpecificationId ?? Guid.Empty,
            machining,
            "height");
    }

    private CabinetComponent CreateDrawer(Cabinet cabinet, CabinetConfiguration config, int drawerIndex, ConstructionRule ruleSet)
    {
        int boardThickness = ruleSet.DefaultBoardThicknessMm;
        int drawerWidth = config.WidthMm - 2 * boardThickness - 20; // Account for drawer slides
        int drawerHeight = config.DrawerHeightsMm[drawerIndex];
        int drawerDepth = config.DepthMm - 50; // Standard drawer depth

        // Drawer Front
        var frontEdgebanding = new List<EdgebandingRequirement>
        {
            new(EdgebandingEdge.Top, ruleSet.EdgeBandThicknessMm, "PVC", EdgebandingType.PVC),
            new(EdgebandingEdge.Bottom, ruleSet.EdgeBandThicknessMm, "PVC", EdgebandingType.PVC),
            new(EdgebandingEdge.Left, ruleSet.EdgeBandThicknessMm, "PVC", EdgebandingType.PVC),
            new(EdgebandingEdge.Right, ruleSet.EdgeBandThicknessMm, "PVC", EdgebandingType.PVC)
        };

        // Drawer Box (sides, bottom, back)
        // This is a simplified version - real implementation would create separate components

        var machining = new MachiningInstructions(
            new List<DrillHole>(),
            frontEdgebanding,
            new List<DadoCut>(),
            new List<Cutout>());

        return new CabinetComponent(
            cabinet.OwnerUserId,
            cabinet.Id,
            $"{cabinet.Name}-{ComponentType.DrawerFront}{drawerIndex + 1:D2}",
            ComponentType.DrawerFront,
            config.WidthMm,
            drawerHeight,
            boardThickness,
            1,
            cabinet.Configuration.MaterialCode != null ? Guid.NewGuid() : Guid.Empty,
            cabinet.Configuration.BoardSpecificationId ?? Guid.Empty,
            machining,
            "height");
    }

    #endregion

    #region Wall Cabinet Generation

    private IEnumerable<CabinetComponent> GenerateWallComponents(Cabinet cabinet, ConstructionRule ruleSet)
    {
        var config = cabinet.Configuration;
        int boardThickness = ruleSet.DefaultBoardThicknessMm;
        int backThickness = ruleSet.BackPanelThicknessMm;

        // Wall cabinets don't have toe kicks
        int carcassHeight = config.HeightMm;
        int carcassDepth = config.DepthMm;

        // 1. Left Side Panel
        yield return CreateWallSidePanel(cabinet, ComponentType.SideLeft, carcassHeight, carcassDepth, true, ruleSet);

        // 2. Right Side Panel
        yield return CreateWallSidePanel(cabinet, ComponentType.SideRight, carcassHeight, carcassDepth, false, ruleSet);

        // 3. Bottom Panel
        yield return CreateBottomPanel(cabinet, config.WidthMm, carcassDepth, ruleSet);

        // 4. Top Panel
        yield return CreateTopPanel(cabinet, config.WidthMm, carcassDepth, ruleSet);

        // 5. Back Panel
        if (config.HasBackPanel)
        {
            yield return CreateBackPanel(cabinet, config.WidthMm, carcassHeight, ruleSet);
        }

        // 6. Shelves
        for (int i = 0; i < config.ShelfCount; i++)
        {
            yield return CreateShelf(cabinet, config.WidthMm, carcassDepth, i, config.ShelfCount, ruleSet);
        }

        // 7. Doors
        for (int i = 0; i < config.DoorCount; i++)
        {
            yield return CreateDoor(cabinet, config, i, carcassHeight, ruleSet);
        }
    }

    private CabinetComponent CreateWallSidePanel(
        Cabinet cabinet, ComponentType type,
        int heightMm, int depthMm, bool isLeft, ConstructionRule ruleSet)
    {
        int boardThickness = ruleSet.DefaultBoardThicknessMm;
        var machining = GenerateSidePanelMachining(cabinet, heightMm, depthMm, isLeft, ruleSet);
        var edgebanding = GenerateSidePanelEdgebanding(isLeft, ruleSet);

        return new CabinetComponent(
            cabinet.OwnerUserId,
            cabinet.Id,
            $"{cabinet.Name}-{type}",
            type,
            boardThickness,
            heightMm,
            depthMm,
            1,
            cabinet.Configuration.MaterialCode != null ? Guid.NewGuid() : Guid.Empty,
            cabinet.Configuration.BoardSpecificationId ?? Guid.Empty,
            new MachiningInstructions(machining.DrillHoles, edgebanding, machining.DadoCuts, machining.Cutouts),
            "height");
    }

    #endregion

    #region Tall Cabinet Generation

    private IEnumerable<CabinetComponent> GenerateTallComponents(Cabinet cabinet, ConstructionRule ruleSet)
    {
        var config = cabinet.Configuration;
        int boardThickness = ruleSet.DefaultBoardThicknessMm;
        int backThickness = ruleSet.BackPanelThicknessMm;
        int toeKickHeight = config.HasToeKick ? config.ToeKickHeightMm : 0;
        int toeKickDepth = config.HasToeKick ? config.ToeKickDepthMm : 0;
        int carcassHeight = config.HeightMm - toeKickHeight;
        int carcassDepth = config.DepthMm - toeKickDepth;

        // Tall cabinets: like base but full height with fixed shelves

        // 1. Left Side Panel
        yield return CreateSidePanel(cabinet, ComponentType.SideLeft, boardThickness, carcassHeight, carcassDepth, true, ruleSet);

        // 2. Right Side Panel
        yield return CreateSidePanel(cabinet, ComponentType.SideRight, boardThickness, carcassHeight, carcassDepth, false, ruleSet);

        // 3. Bottom Panel
        yield return CreateBottomPanel(cabinet, config.WidthMm, carcassDepth, ruleSet);

        // 4. Top Panel
        yield return CreateTopPanel(cabinet, config.WidthMm, carcassDepth, ruleSet);

        // 5. Back Panel
        if (config.HasBackPanel)
        {
            yield return CreateBackPanel(cabinet, config.WidthMm, carcassHeight, ruleSet);
        }

        // 6. Fixed Shelves (typically 3-5 for tall cabinets)
        for (int i = 0; i < config.ShelfCount; i++)
        {
            yield return CreateShelf(cabinet, config.WidthMm, carcassDepth, i, config.ShelfCount, ruleSet);
        }

        // 7. Toe Kick
        if (config.HasToeKick)
        {
            yield return CreateToeKick(cabinet, config.WidthMm, toeKickHeight, toeKickDepth, ruleSet);
        }

        // 8. Doors (upper and lower sections)
        for (int i = 0; i < config.DoorCount; i++)
        {
            // Tall cabinets often have 2 doors (upper/lower)
            int doorHeight = (carcassHeight / config.DoorCount) - ruleSet.DoorGapMm * 2;
            yield return CreateDoor(cabinet, config, i, doorHeight, ruleSet);
        }
    }

    #endregion

    #region Corner Cabinet Generation

    private IEnumerable<CabinetComponent> GenerateCornerComponents(Cabinet cabinet, ConstructionRule ruleSet)
    {
        var config = cabinet.Configuration;
        int boardThickness = ruleSet.DefaultBoardThicknessMm;
        int backThickness = ruleSet.BackPanelThicknessMm;
        int toeKickHeight = config.HasToeKick ? config.ToeKickHeightMm : 0;
        int toeKickDepth = config.HasToeKick ? config.ToeKickDepthMm : 0;
        int carcassHeight = config.HeightMm - toeKickHeight;
        int carcassDepth = config.DepthMm - toeKickDepth;

        // Corner cabinets are complex - simplified implementation for blind corner
        // Full implementation would handle: blind corner, lazy susan, diagonal corner

        // 1. Back Left Panel (along back wall)
        yield return CreateCornerBackPanel(cabinet, ComponentType.SideLeft, carcassHeight, carcassDepth, ruleSet);

        // 2. Back Right Panel
        yield return CreateCornerBackPanel(cabinet, ComponentType.SideRight, carcassHeight, carcassDepth, ruleSet);

        // 3. Bottom Panel (L-shaped or rectangular with cutout)
        yield return CreateBottomPanel(cabinet, config.WidthMm, carcassDepth, ruleSet);

        // 4. Top Panel/Stretcher
        if (config.DrawerCount == 0)
        {
            yield return CreateTopPanel(cabinet, config.WidthMm, carcassDepth, ruleSet);
        }
        else
        {
            yield return CreateTopStretcher(cabinet, config.WidthMm, carcassDepth, ruleSet);
        }

        // 5. Back Panel
        if (config.HasBackPanel)
        {
            yield return CreateBackPanel(cabinet, config.WidthMm, carcassHeight, ruleSet);
        }

        // 6. Shelves
        for (int i = 0; i < config.ShelfCount; i++)
        {
            yield return CreateShelf(cabinet, config.WidthMm, carcassDepth, i, config.ShelfCount, ruleSet);
        }

        // 7. Toe Kick
        if (config.HasToeKick)
        {
            yield return CreateToeKick(cabinet, config.WidthMm, toeKickHeight, toeKickDepth, ruleSet);
        }

        // 8. Door (single for blind corner)
        if (config.DoorCount > 0)
        {
            yield return CreateDoor(cabinet, config, 0, carcassHeight, ruleSet);
        }
    }

    private CabinetComponent CreateCornerBackPanel(
        Cabinet cabinet, ComponentType type,
        int heightMm, int depthMm, ConstructionRule ruleSet)
    {
        int boardThickness = ruleSet.DefaultBoardThicknessMm;
        var machining = GenerateSidePanelMachining(cabinet, heightMm, depthMm, type == ComponentType.SideLeft, ruleSet);
        var edgebanding = GenerateSidePanelEdgebanding(type == ComponentType.SideLeft, ruleSet);

        return new CabinetComponent(
            cabinet.OwnerUserId,
            cabinet.Id,
            $"{cabinet.Name}-{type}",
            type,
            boardThickness,
            heightMm,
            depthMm,
            1,
            cabinet.Configuration.MaterialCode != null ? Guid.NewGuid() : Guid.Empty,
            cabinet.Configuration.BoardSpecificationId ?? Guid.Empty,
            new MachiningInstructions(machining.DrillHoles, edgebanding, machining.DadoCuts, machining.Cutouts),
            "height");
    }

    #endregion
}