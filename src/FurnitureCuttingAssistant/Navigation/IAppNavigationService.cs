namespace FurnitureCuttingAssistant.Navigation;

public interface IAppNavigationService
{
    Task GoToNewProjectAsync();
    Task GoToProjectDetailsAsync(Guid projectId, bool replaceCurrent = false);
    Task GoToProjectsAsync();
    Task GoToProjectMaterialsAsync(Guid projectId);
    Task GoToMaterialCatalogAsync(Guid projectId);
    Task GoToNewMaterialAsync(Guid? projectId = null);
    Task GoToNewElementAsync(Guid projectId);
    Task GoToElementDetailsAsync(Guid elementId, bool replaceCurrent = false);
    Task GoToEditElementAsync(Guid elementId);
    Task GoBackAsync();
    Task<string?> ShowProjectActionsAsync(string projectName);
    Task<string?> PromptForProjectNameAsync(string currentName);
    Task<bool> ConfirmDeleteProjectAsync(string projectName);
    Task ShowMessageAsync(string title, string message);
    Task<bool> ConfirmRemoveMaterialAsync(string materialName);
    Task<bool> ConfirmDeleteElementAsync(int partCount);
}
