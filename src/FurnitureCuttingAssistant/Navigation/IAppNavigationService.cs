namespace FurnitureCuttingAssistant.Navigation;

public interface IAppNavigationService
{
    Task GoToNewProjectAsync();
    Task GoToProjectDetailsAsync(Guid projectId, bool replaceCurrent = false);
    Task GoToProjectsAsync();
    Task GoBackAsync();
    Task<string?> ShowProjectActionsAsync(string projectName);
    Task<string?> PromptForProjectNameAsync(string currentName);
    Task<bool> ConfirmDeleteProjectAsync(string projectName);
    Task ShowMessageAsync(string title, string message);
}
