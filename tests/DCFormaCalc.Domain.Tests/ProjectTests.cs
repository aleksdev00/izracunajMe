using DCFormaCalc.Domain.Common;
using DCFormaCalc.Domain.Entities;

namespace DCFormaCalc.Domain.Tests;

public sealed class ProjectTests
{
    [Fact]
    public void Constructor_WithValidInput_CreatesOwnedProject()
    {
        var ownerId = Guid.NewGuid();

        var project = new Project(ownerId, "  Kitchen Remodel 2026  ", "  L-shaped walnut kitchen  ");

        Assert.NotEqual(Guid.Empty, project.Id);
        Assert.Equal(ownerId, project.OwnerUserId);
        Assert.Equal("Kitchen Remodel 2026", project.Name);
        Assert.Equal("L-shaped walnut kitchen", project.Description);
        Assert.True(project.IsOwnedBy(ownerId));
    }

    [Fact]
    public void Constructor_WithEmptyOwnerId_ThrowsDomainException()
    {
        Assert.Throws<DomainException>(() => new Project(Guid.Empty, "Valid Name"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Constructor_WithBlankName_ThrowsDomainException(string invalidName)
    {
        Assert.Throws<DomainException>(() => new Project(Guid.NewGuid(), invalidName));
    }

    [Fact]
    public void Rename_WithNameExceedingMaxLength_ThrowsDomainException()
    {
        var project = new Project(Guid.NewGuid(), "Initial");
        string longName = new('A', 151);

        Assert.Throws<DomainException>(() => project.Rename(longName));
    }

    [Fact]
    public void IsOwnedBy_WithDifferentOrEmptyUserId_ReturnsFalse()
    {
        var ownerId = Guid.NewGuid();
        var otherId = Guid.NewGuid();
        var project = new Project(ownerId, "Island Unit");

        Assert.False(project.IsOwnedBy(otherId));
        Assert.False(project.IsOwnedBy(Guid.Empty));
    }
}
