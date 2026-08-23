using FurnitureCuttingAssistant.Core.Application.Validation;
using FurnitureCuttingAssistant.Core.Domain.Entities;
using FurnitureCuttingAssistant.Core.Domain.Enums;
using FurnitureCuttingAssistant.Core.Domain.Validation;

namespace FurnitureCuttingAssistant.Tests;

public class ProjectValidatorTests
{
    [Fact]
    public void ValidNamePasses() => Assert.True(ProjectValidator.Validate(new() { Name = "Project" }).IsValid);

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void MissingNameFails(string name)
    {
        var result = ProjectValidator.Validate(new() { Name = name });
        AssertError(result, ValidationErrorCode.ProjectNameRequired);
    }

    private static void AssertError(ValidationResult result, ValidationErrorCode code)
    {
        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.Code == code);
    }
}

public class FurnitureElementValidatorTests
{
    [Fact]
    public void ValidElementPasses() => Assert.True(FurnitureElementValidator.Validate(ValidElement()).IsValid);

    [Fact]
    public void MissingNameFails()
    {
        var element = ValidElement();
        element.Name = " ";
        AssertError(element, ValidationErrorCode.ElementNameRequired);
    }

    [Fact]
    public void NullWidthFails()
    {
        var element = ValidElement();
        element.Width = null;
        AssertError(element, ValidationErrorCode.ElementWidthInvalid);
    }

    [Fact]
    public void ZeroWidthFails()
    {
        var element = ValidElement();
        element.Width = 0;
        AssertError(element, ValidationErrorCode.ElementWidthInvalid);
    }

    [Fact]
    public void NegativeHeightFails()
    {
        var element = ValidElement();
        element.Height = -1;
        AssertError(element, ValidationErrorCode.ElementHeightInvalid);
    }

    [Fact]
    public void ZeroDepthFails()
    {
        var element = ValidElement();
        element.Depth = 0;
        AssertError(element, ValidationErrorCode.ElementDepthInvalid);
    }

    [Fact]
    public void NullDepthIsValid()
    {
        var element = ValidElement();
        element.Depth = null;
        Assert.True(FurnitureElementValidator.Validate(element).IsValid);
    }

    [Fact]
    public void PositiveDepthIsValid() => Assert.True(FurnitureElementValidator.Validate(ValidElement()).IsValid);

    [Fact]
    public void NegativeDepthFails()
    {
        var element = ValidElement();
        element.Depth = -1;
        AssertError(element, ValidationErrorCode.ElementDepthInvalid);
    }

    private static FurnitureElement ValidElement() => new() { Name = "Element", Width = 1, Height = 1, Depth = 1 };

    private static void AssertError(FurnitureElement element, ValidationErrorCode code) =>
        Assert.Contains(FurnitureElementValidator.Validate(element).Errors, error => error.Code == code);
}

public class PartValidatorTests
{
    [Fact]
    public void ValidPartPasses() => Assert.True(PartValidator.Validate(ValidPart()).IsValid);

    [Fact]
    public void EmptyNameFails()
    {
        var part = ValidPart();
        part.Name = "";
        AssertError(part, ValidationErrorCode.PartNameRequired);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void NonPositiveQuantityFails(int quantity)
    {
        var part = ValidPart();
        part.Quantity = quantity;
        AssertError(part, ValidationErrorCode.PartQuantityInvalid);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void NonPositiveLengthFails(decimal length)
    {
        var part = ValidPart();
        part.Length = length;
        AssertError(part, ValidationErrorCode.PartLengthInvalid);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void NonPositiveWidthFails(decimal width)
    {
        var part = ValidPart();
        part.Width = width;
        AssertError(part, ValidationErrorCode.PartWidthInvalid);
    }

    [Fact]
    public void MissingMaterialIdFails()
    {
        var part = ValidPart();
        part.MaterialId = Guid.Empty;
        AssertError(part, ValidationErrorCode.PartMaterialRequired);
    }

    [Fact]
    public void MultipleInvalidFieldsReturnAllErrors()
    {
        var result = PartValidator.Validate(new() { Name = "", Quantity = 0, Length = -12, Width = 0, MaterialId = Guid.Empty });

        Assert.Equal(5, result.Errors.Count);
        Assert.Equal(
            [ValidationErrorCode.PartNameRequired, ValidationErrorCode.PartQuantityInvalid, ValidationErrorCode.PartLengthInvalid,
                ValidationErrorCode.PartWidthInvalid, ValidationErrorCode.PartMaterialRequired],
            result.Errors.Select(error => error.Code));
    }

    private static Part ValidPart() => new() { Name = "Part", Quantity = 1, Length = 1, Width = 1, MaterialId = Guid.NewGuid() };

    private static void AssertError(Part part, ValidationErrorCode code) =>
        Assert.Contains(PartValidator.Validate(part).Errors, error => error.Code == code);
}

public class MaterialValidatorTests
{
    [Fact]
    public void ValidMaterialPasses() => Assert.True(MaterialValidator.Validate(ValidMaterial()).IsValid);

    [Fact]
    public void MissingNameFails()
    {
        var material = ValidMaterial();
        material.Name = " ";
        AssertError(material, ValidationErrorCode.MaterialNameRequired);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void NonPositiveThicknessFails(decimal thickness)
    {
        var material = ValidMaterial();
        material.Thickness = thickness;
        AssertError(material, ValidationErrorCode.MaterialThicknessInvalid);
    }

    [Fact]
    public void ArbitraryPositiveDecimalThicknessPasses()
    {
        var first = ValidMaterial();
        first.Thickness = 18.5m;
        var sameName = ValidMaterial();
        sameName.Name = first.Name;
        sameName.Thickness = 0.8m;

        Assert.True(MaterialValidator.Validate(first).IsValid);
        Assert.True(MaterialValidator.Validate(sameName).IsValid);
    }

    private static Material ValidMaterial() => new() { Name = "Material", Thickness = 1, Type = MaterialType.Other };
    private static void AssertError(Material material, ValidationErrorCode code) =>
        Assert.Contains(MaterialValidator.Validate(material).Errors, error => error.Code == code);
}

public class EdgeBandValidatorTests
{
    [Fact]
    public void ValidEdgeBandPasses() => Assert.True(EdgeBandValidator.Validate(ValidEdgeBand()).IsValid);

    [Fact]
    public void MissingNameFails()
    {
        var edgeBand = ValidEdgeBand();
        edgeBand.Name = "";
        AssertError(edgeBand, ValidationErrorCode.EdgeBandNameRequired);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void NonPositiveThicknessFails(decimal thickness)
    {
        var edgeBand = ValidEdgeBand();
        edgeBand.Thickness = thickness;
        AssertError(edgeBand, ValidationErrorCode.EdgeBandThicknessInvalid);
    }

    [Theory]
    [InlineData("0.8")]
    [InlineData("2.0")]
    public void PositiveDecimalThicknessPasses(string thickness)
    {
        var edgeBand = ValidEdgeBand();
        edgeBand.Thickness = decimal.Parse(thickness, System.Globalization.CultureInfo.InvariantCulture);
        Assert.True(EdgeBandValidator.Validate(edgeBand).IsValid);
    }

    private static EdgeBand ValidEdgeBand() => new() { Name = "Edge band", Thickness = 1, Type = EdgeBandType.Other };
    private static void AssertError(EdgeBand edgeBand, ValidationErrorCode code) =>
        Assert.Contains(EdgeBandValidator.Validate(edgeBand).Errors, error => error.Code == code);
}

public class EdgeBandAssignmentValidatorTests
{
    [Fact]
    public void ValidAssignmentPasses()
    {
        var assignment = new EdgeBandAssignment { PartId = Guid.NewGuid(), EdgeBandId = Guid.NewGuid(), Side = EdgeSide.Top };
        Assert.True(EdgeBandAssignmentValidator.Validate(assignment).IsValid);
    }

    [Fact]
    public void InvalidIdentityAndSideReturnAllErrors()
    {
        var result = EdgeBandAssignmentValidator.Validate(new() { Side = (EdgeSide)999 });
        Assert.Equal(3, result.Errors.Count);
        Assert.Contains(result.Errors, error => error.Code == ValidationErrorCode.EdgeBandAssignmentPartRequired);
        Assert.Contains(result.Errors, error => error.Code == ValidationErrorCode.EdgeBandAssignmentEdgeBandRequired);
        Assert.Contains(result.Errors, error => error.Code == ValidationErrorCode.EdgeBandAssignmentSideInvalid);
    }
}
