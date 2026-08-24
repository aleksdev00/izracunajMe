namespace FurnitureCuttingAssistant.Navigation;

public static class NavigationRoutes
{
    public const string Projects = "projects";
    public const string Materials = "materials";
    public const string NewProject = "new-project";
    public const string ProjectDetails = "project-details";
    public const string ProjectMaterials = "project-materials";
    public const string MaterialCatalog = "project-material-catalog";
    public const string NewMaterial = "new-material";
    public const string NewElement = "new-element";
    public const string ElementDetails = "element-details";
    public const string EditElement = "edit-element";
    public const string NewPart = "new-part";
    public const string EditPart = "edit-part";
    public const string EdgeBanding = "edge-banding";
    public const string NewEdgeBand = "new-edge-band";
    public const string FinalPartsList = "final-parts-list";
    public const string ProductionOverview = "production-overview";

    public const string ProjectId = "projectId";
    public const string ElementId = "elementId";
    public const string PartId = "partId";

    public static IReadOnlyList<string> RegisteredRoutes { get; } =
    [
        NewProject, ProjectDetails, ProjectMaterials, MaterialCatalog, NewMaterial,
        NewElement, EditElement, ElementDetails, NewPart, EditPart, EdgeBanding,
        NewEdgeBand, FinalPartsList, ProductionOverview
    ];

    public static string WithProject(string route, Guid projectId) => WithId(route, ProjectId, projectId);
    public static string WithElement(string route, Guid elementId) => WithId(route, ElementId, elementId);
    public static string WithPart(string route, Guid partId) => WithId(route, PartId, partId);
    public static string ReplaceWithProject(string route, Guid projectId) => $"../{WithProject(route, projectId)}";
    public static string ReplaceWithElement(string route, Guid elementId) => $"../{WithElement(route, elementId)}";

    private static string WithId(string route, string key, Guid id) => $"{route}?{key}={id:D}";
}
