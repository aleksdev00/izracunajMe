using FurnitureCuttingAssistant.Core.Domain.Entities;
using FurnitureCuttingAssistant.Core.Domain.Enums;

namespace FurnitureCuttingAssistant.Tests;

public class DomainDefaultsTests
{
    [Fact]
    public void ProjectDefaultsIncludeIdentityAndEmptyCollections()
    {
        var project = new Project();

        Assert.NotEqual(Guid.Empty, project.Id);
        Assert.NotNull(project.Elements);
        Assert.Empty(project.Elements);
        Assert.NotNull(project.Materials);
        Assert.Empty(project.Materials);
    }

    [Fact]
    public void FurnitureElementStartsWithEmptyParts()
    {
        var element = new FurnitureElement();

        Assert.NotNull(element.Parts);
        Assert.Empty(element.Parts);
    }

    [Fact]
    public void PartDefaultsIncludeManualOriginAndEmptyEdgeBandAssignments()
    {
        var part = new Part();

        Assert.Equal(1, part.Quantity);
        Assert.Equal(PartValueOrigin.Manual, part.ValueOrigin);
        Assert.False(part.IsManuallyModified);
        Assert.NotNull(part.EdgeBandAssignments);
        Assert.Empty(part.EdgeBandAssignments);
    }

    [Fact]
    public void MaterialDefaultsToActiveAndNotCustom()
    {
        var material = new Material();

        Assert.True(material.IsActive);
        Assert.False(material.IsCustom);
    }

    [Fact]
    public void EdgeBandDefaultsToActiveAndNotCustom()
    {
        var edgeBand = new EdgeBand();

        Assert.True(edgeBand.IsActive);
        Assert.False(edgeBand.IsCustom);
    }
}
