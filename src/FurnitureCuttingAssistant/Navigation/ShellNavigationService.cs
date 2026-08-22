namespace FurnitureCuttingAssistant.Navigation;

public sealed class ShellNavigationService : IAppNavigationService
{
    public Task GoToNewProjectAsync() => Shell.Current.GoToAsync(NavigationRoutes.NewProject);

    public Task GoToProjectDetailsAsync(Guid projectId, bool replaceCurrent = false)
    {
        var prefix = replaceCurrent ? "../" : string.Empty;
        return Shell.Current.GoToAsync($"{prefix}{NavigationRoutes.ProjectDetails}?projectId={projectId:D}");
    }

    public Task GoToProjectsAsync() => Shell.Current.GoToAsync($"//{NavigationRoutes.Projects}");
    public Task GoToProjectMaterialsAsync(Guid projectId) => Shell.Current.GoToAsync($"{NavigationRoutes.ProjectMaterials}?projectId={projectId:D}");
    public Task GoToMaterialCatalogAsync(Guid projectId) => Shell.Current.GoToAsync($"{NavigationRoutes.MaterialCatalog}?projectId={projectId:D}");
    public Task GoToNewMaterialAsync(Guid? projectId = null) => Shell.Current.GoToAsync(projectId.HasValue ? $"{NavigationRoutes.NewMaterial}?projectId={projectId.Value:D}" : NavigationRoutes.NewMaterial);
    public Task GoToNewElementAsync(Guid projectId) => Shell.Current.GoToAsync($"{NavigationRoutes.NewElement}?projectId={projectId:D}");
    public Task GoToElementDetailsAsync(Guid elementId, bool replaceCurrent = false) => Shell.Current.GoToAsync($"{(replaceCurrent ? "../" : string.Empty)}{NavigationRoutes.ElementDetails}?elementId={elementId:D}");
    public Task GoToEditElementAsync(Guid elementId) => Shell.Current.GoToAsync($"{NavigationRoutes.EditElement}?elementId={elementId:D}");
    public Task GoBackAsync() => Shell.Current.GoToAsync("..");

    public Task<string?> ShowProjectActionsAsync(string projectName) =>
        Shell.Current.DisplayActionSheetAsync(projectName, "Odustani", null, "Preimenuj", "Obriši");

    public Task<string?> PromptForProjectNameAsync(string currentName) =>
        Shell.Current.DisplayPromptAsync("Preimenuj projekat", "Naziv", "Sačuvaj", "Otkaži", initialValue: currentName, maxLength: 120);

    public Task<bool> ConfirmDeleteProjectAsync(string projectName) =>
        Shell.Current.DisplayAlertAsync("Obriši projekat?", $"Projekat „{projectName}“, svi elementi i delovi biće trajno obrisani.", "Obriši projekat", "Odustani");

    public Task ShowMessageAsync(string title, string message) => Shell.Current.DisplayAlertAsync(title, message, "U redu");
    public Task<bool> ConfirmRemoveMaterialAsync(string materialName) =>
        Shell.Current.DisplayAlertAsync("Ukloni iz projekta?", $"„{materialName}“ će ostati u katalogu materijala.", "Ukloni", "Odustani");
    public Task<bool> ConfirmDeleteElementAsync(int partCount)
    {
        var message = partCount > 0 ? $"Biće obrisano {partCount} delova iz ovog elementa." : string.Empty;
        return Shell.Current.DisplayAlertAsync("Obriši element?", message, "Obriši element", "Odustani");
    }
}
