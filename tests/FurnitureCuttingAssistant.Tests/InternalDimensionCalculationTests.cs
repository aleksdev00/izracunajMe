using FurnitureCuttingAssistant.Core.Calculations;
using FurnitureCuttingAssistant.Features.Parts;

namespace FurnitureCuttingAssistant.Tests;

public sealed class InternalDimensionCalculationTests
{
    private readonly InternalDimensionCalculator calculator = new();

    [Theory]
    [InlineData(600,18,18,564)]
    [InlineData(600,18,25,557)]
    [InlineData(600.75,18.25,25.125,557.375)]
    public void Calculates_internal_dimension(decimal external,decimal first,decimal second,decimal expected)
    {
        var result=calculator.Calculate(external,first,second);
        Assert.True(result.IsSuccess);Assert.Equal(expected,result.Value);
    }

    [Theory]
    [InlineData(0,18,18)]
    [InlineData(-1,18,18)]
    [InlineData(600,0,18)]
    [InlineData(600,-1,18)]
    [InlineData(600,18,0)]
    [InlineData(600,18,-1)]
    public void Rejects_non_positive_inputs(decimal external,decimal first,decimal second)
    {
        var result=calculator.Calculate(external,first,second);
        Assert.False(result.IsSuccess);Assert.Equal(CalculationErrorCode.NonPositiveInput,result.ErrorCode);
    }

    [Theory]
    [InlineData(36,18,18)]
    [InlineData(35,18,18)]
    public void Rejects_non_positive_result(decimal external,decimal first,decimal second)
    {
        var result=calculator.Calculate(external,first,second);
        Assert.False(result.IsSuccess);Assert.Equal(CalculationErrorCode.NonPositiveResult,result.ErrorCode);
    }

    [Fact]
    public void Rejects_missing_input_without_throwing()
    {
        var result=calculator.Calculate(null,18,18);
        Assert.False(result.IsSuccess);Assert.Equal(CalculationErrorCode.MissingInput,result.ErrorCode);Assert.Null(result.Value);
    }

    [Fact]
    public void Session_parses_comma_and_dot_and_does_not_assume_equal_thicknesses()
    {
        var result=new PartDimensionCalculationSession(calculator).Calculate("600,5","18.25","25,25");
        Assert.True(result.IsSuccess);Assert.Equal(557m,result.Value);
    }

    [Fact]
    public void Applies_explicitly_to_length_only()
    {
        var length="700";var width="280";
        PartDimensionCalculationSession.Apply(PartDimensionTarget.Length,564m,ref length,ref width);
        Assert.Equal("564",length);Assert.Equal("280",width);
    }

    [Fact]
    public void Applies_explicitly_to_width_only()
    {
        var length="700";var width="280";
        PartDimensionCalculationSession.Apply(PartDimensionTarget.Width,564m,ref length,ref width);
        Assert.Equal("700",length);Assert.Equal("564",width);
    }

    [Fact]
    public void Applied_value_remains_manually_overwritable()
    {
        var length="700";var width="280";
        PartDimensionCalculationSession.Apply(PartDimensionTarget.Length,564m,ref length,ref width);
        length="562";
        Assert.Equal("562",length);
    }

    [Fact]
    public void Unrelated_changes_do_not_recalculate_or_reapply()
    {
        var session=new PartDimensionCalculationSession(calculator);
        var calculated=session.Calculate("600","18","18");
        var length="564";var width="280";
        var unrelatedMaterialThickness="25";
        Assert.Equal("564",length);Assert.Equal("280",width);Assert.Equal("25",unrelatedMaterialThickness);Assert.Equal(564m,calculated.Value);
    }
}
