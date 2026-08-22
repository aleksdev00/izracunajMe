using FurnitureCuttingAssistant.Core.Domain.Enums;

namespace FurnitureCuttingAssistant.Tests;

public class DomainEnumTests
{
    [Fact]
    public void MaterialTypeContainsDocumentedMembers()
    {
        Assert.Equal(
            ["Chipboard", "Worktop", "HdfHardboard", "Mdf", "Other"],
            Enum.GetNames<MaterialType>());
    }

    [Fact]
    public void EdgeBandTypeContainsDocumentedMembers()
    {
        Assert.Equal(
            ["Abs", "Pvc", "Melamine", "Veneer", "Other"],
            Enum.GetNames<EdgeBandType>());
    }

    [Fact]
    public void PartValueOriginContainsDocumentedMembers()
    {
        Assert.Equal(
            ["Manual", "Calculated", "Template", "Imported"],
            Enum.GetNames<PartValueOrigin>());
    }

    [Fact]
    public void EdgeSideUsesDocumentedOrdering()
    {
        Assert.Equal(
            [EdgeSide.Top, EdgeSide.Right, EdgeSide.Bottom, EdgeSide.Left],
            Enum.GetValues<EdgeSide>());
    }
}
