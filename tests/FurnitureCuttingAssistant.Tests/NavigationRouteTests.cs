using FurnitureCuttingAssistant.Navigation;

namespace FurnitureCuttingAssistant.Tests;

public sealed class NavigationRouteTests
{
    [Fact]
    public void EveryRegisteredRouteIsFlatAndUnique()
    {
        Assert.Equal(NavigationRoutes.RegisteredRoutes.Count, NavigationRoutes.RegisteredRoutes.Distinct(StringComparer.Ordinal).Count());
        Assert.All(NavigationRoutes.RegisteredRoutes, route =>
        {
            Assert.DoesNotContain('/', route);
            Assert.DoesNotContain('?', route);
        });
        Assert.DoesNotContain(NavigationRoutes.Projects, NavigationRoutes.RegisteredRoutes);
        Assert.DoesNotContain(NavigationRoutes.Materials, NavigationRoutes.RegisteredRoutes);
    }

    [Fact]
    public void MaterialWorkflowPreservesProjectId()
    {
        var projectId = Guid.NewGuid();

        Assert.Equal($"project-materials?projectId={projectId:D}", NavigationRoutes.WithProject(NavigationRoutes.ProjectMaterials, projectId));
        Assert.Equal($"project-material-catalog?projectId={projectId:D}", NavigationRoutes.WithProject(NavigationRoutes.MaterialCatalog, projectId));
        Assert.Equal($"new-material?projectId={projectId:D}", NavigationRoutes.WithProject(NavigationRoutes.NewMaterial, projectId));
    }

    [Fact]
    public void PartWorkflowPreservesElementAndPartIds()
    {
        var elementId = Guid.NewGuid();
        var partId = Guid.NewGuid();

        Assert.Equal($"new-part?elementId={elementId:D}", NavigationRoutes.WithElement(NavigationRoutes.NewPart, elementId));
        Assert.Equal($"edit-part?partId={partId:D}", NavigationRoutes.WithPart(NavigationRoutes.EditPart, partId));
        Assert.Equal($"edge-banding?partId={partId:D}", NavigationRoutes.WithPart(NavigationRoutes.EdgeBanding, partId));
    }

    [Fact]
    public void CreateSuccessReplacementRoutesPopOnlyTheEditor()
    {
        var projectId = Guid.NewGuid();
        var elementId = Guid.NewGuid();

        Assert.Equal($"../project-details?projectId={projectId:D}", NavigationRoutes.ReplaceWithProject(NavigationRoutes.ProjectDetails, projectId));
        Assert.Equal($"../element-details?elementId={elementId:D}", NavigationRoutes.ReplaceWithElement(NavigationRoutes.ElementDetails, elementId));
    }
}
