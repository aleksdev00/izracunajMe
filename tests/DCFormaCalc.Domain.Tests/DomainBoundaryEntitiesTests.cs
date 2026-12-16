using DCFormaCalc.Domain.Common;
using DCFormaCalc.Domain.Entities;

namespace DCFormaCalc.Domain.Tests;

public sealed class DomainBoundaryEntitiesTests
{
    [Fact]
    public void HierarchyEntities_WithValidIdentifiers_PreserveOwnershipAndParentLinks()
    {
        var ownerId = Guid.NewGuid();
        var project = new Project(ownerId, "Apartment 4B");
        var kitchen = new Kitchen(ownerId, project.Id, "Main Kitchen", 3000, 2500, 2400);
        
        var cabinetConfig = new CabinetConfiguration(
            800, 720, 560, 1, 0, [], 1, HingeSide.Left, true, 100, 50, true, "W1000", null);
        var cabinet = new Cabinet(ownerId, kitchen.Id, "Base Sink 800", CabinetType.Base, cabinetConfig, 0, 0, 0);
        
        var machining = new MachiningInstructions([], [], [], []);
        var component = new CabinetComponent(ownerId, cabinet.Id, "Left Side Panel", ComponentType.SideLeft, 18, 720, 560, 1, Guid.NewGuid(), Guid.NewGuid(), machining, "height");
        
        var material = new Material(ownerId, "Egger White", "W1000");
        var boardSpec = new BoardSpecification(ownerId, material.Id, "18mm Standard", 18, 2800, 2070);
        var rule = new ConstructionRule(ownerId, "Inset Back Panel");

        Assert.Equal(ownerId, kitchen.OwnerUserId);
        Assert.Equal(project.Id, kitchen.ProjectId);
        Assert.Equal(kitchen.Id, cabinet.KitchenId);
        Assert.Equal(cabinet.Id, component.CabinetId);
        Assert.Equal(material.Id, boardSpec.MaterialId);
        Assert.Equal("W1000", material.Code);
        Assert.Equal("Inset Back Panel", rule.Name);
    }

    [Fact]
    public void DomainEntities_WithEmptyIds_ThrowDomainException()
    {
        var ownerId = Guid.NewGuid();
        
        var cabinetConfig = new CabinetConfiguration(
            800, 720, 560, 1, 0, [], 1, HingeSide.Left, true, 100, 50, true, "W1000", null);
        var machining = new MachiningInstructions([], [], [], []);

        Assert.Throws<DomainException>(() => new User(Guid.Empty, "a@b.com", "Alex"));
        Assert.Throws<DomainException>(() => new Kitchen(ownerId, Guid.Empty, "Main", 3000, 2500, 2400));
        Assert.Throws<DomainException>(() => new Cabinet(ownerId, Guid.Empty, "Base", CabinetType.Base, cabinetConfig, 0, 0, 0));
        Assert.Throws<DomainException>(() => new CabinetComponent(ownerId, Guid.Empty, "Side", ComponentType.SideLeft, 18, 720, 560, 1, Guid.NewGuid(), Guid.NewGuid(), machining, "height"));
        Assert.Throws<DomainException>(() => new BoardSpecification(ownerId, Guid.Empty, "18mm", 18, 2800, 2070));
        Assert.Throws<DomainException>(() => new ConstructionRule(Guid.Empty, "Default Rule"));
    }

    [Fact]
    public void Kitchen_WithInvalidDimensions_ThrowsDomainException()
    {
        var ownerId = Guid.NewGuid();
        var projectId = Guid.NewGuid();

        Assert.Throws<DomainException>(() => new Kitchen(ownerId, projectId, "Test", 0, 2500, 2400));
        Assert.Throws<DomainException>(() => new Kitchen(ownerId, projectId, "Test", 3000, -1, 2400));
        Assert.Throws<DomainException>(() => new Kitchen(ownerId, projectId, "Test", 3000, 2500, 0));
    }

    [Fact]
    public void Kitchen_UpdateDimensions_ValidatesInput()
    {
        var ownerId = Guid.NewGuid();
        var projectId = Guid.NewGuid();
        var kitchen = new Kitchen(ownerId, projectId, "Test", 3000, 2500, 2400);

        Assert.Throws<DomainException>(() => kitchen.UpdateDimensions(0, 2500, 2400));
        Assert.Throws<DomainException>(() => kitchen.UpdateDimensions(3000, -1, 2400));
        Assert.Throws<DomainException>(() => kitchen.UpdateDimensions(3000, 2500, 0));

        // Valid update should work
        kitchen.UpdateDimensions(3500, 2600, 2500);
        Assert.Equal(3500, kitchen.WidthMm);
        Assert.Equal(2600, kitchen.DepthMm);
        Assert.Equal(2500, kitchen.HeightMm);
    }
}
