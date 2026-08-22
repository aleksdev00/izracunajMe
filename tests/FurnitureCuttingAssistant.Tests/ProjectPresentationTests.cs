using FurnitureCuttingAssistant.Core.Application.Validation;
using FurnitureCuttingAssistant.Features.Projects;

namespace FurnitureCuttingAssistant.Tests;

public sealed class ProjectPresentationTests
{
    [Fact]
    public void Project_name_required_maps_to_approved_serbian_message()
    {
        var errors = new[] { new ValidationError(ValidationErrorCode.ProjectNameRequired, "Name") };
        Assert.Equal("Unesi naziv projekta.", ProjectPresentation.ValidationMessage(errors));
    }

    [Theory]
    [InlineData(0, "0 elemenata")]
    [InlineData(1, "1 element")]
    [InlineData(8, "8 elemenata")]
    public void Element_count_is_never_faked(int count, string expected) => Assert.Equal(expected, ProjectPresentation.ElementCount(count));

    [Fact]
    public void Last_modified_uses_approved_relative_serbian_text()
    {
        var now = new DateTimeOffset(2026, 8, 22, 12, 0, 0, TimeSpan.Zero);
        Assert.Equal("Izmenjeno danas", ProjectPresentation.LastModified(now.AddHours(-1), now));
        Assert.Equal("Izmenjeno juče", ProjectPresentation.LastModified(now.AddDays(-1), now));
        Assert.Equal("Izmenjeno 20. avg", ProjectPresentation.LastModified(now.AddDays(-2), now));
    }
}
