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
    Task GoToNewPartAsync(Guid elementId);
    Task GoToEditPartAsync(Guid partId);
    Task GoToEdgeBandingAsync(Guid partId);
    Task GoToNewEdgeBandAsync();
    Task ReturnFromPartAsync();
    Task GoToFinalPartsListAsync(Guid projectId);
    Task GoToProductionOverviewAsync(Guid projectId);
    Task GoBackAsync();
    Task<string?> ShowProjectActionsAsync(string projectName);
    Task<string?> PromptForProjectNameAsync(string currentName);
    Task<string?> PromptForDocumentDisplayNameAsync();
    Task<bool> ConfirmDeleteProjectAsync(string projectName);
    Task<bool> ConfirmArchiveProjectAsync();
    Task ShowMessageAsync(string title, string message);
    Task<bool> ConfirmRemoveMaterialAsync(string materialName);
    Task<bool> ConfirmDeleteElementAsync(int partCount);
    Task<bool> ConfirmDeletePartAsync(string partName);
    Task<int?> SelectMaterialAsync(IReadOnlyList<string> materialNames);
}
