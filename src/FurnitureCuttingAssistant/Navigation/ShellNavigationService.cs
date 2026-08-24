namespace FurnitureCuttingAssistant.Navigation;

public sealed class ShellNavigationService : IAppNavigationService
{
    public Task GoToNewProjectAsync() => Shell.Current.GoToAsync(NavigationRoutes.NewProject);

    public Task GoToProjectDetailsAsync(Guid projectId, bool replaceCurrent = false)
    {
        var route = replaceCurrent
            ? NavigationRoutes.ReplaceWithProject(NavigationRoutes.ProjectDetails, projectId)
            : NavigationRoutes.WithProject(NavigationRoutes.ProjectDetails, projectId);
        return Shell.Current.GoToAsync(route);
    }

    public Task GoToProjectsAsync() => Shell.Current.GoToAsync($"//{NavigationRoutes.Projects}");
    public Task GoToProjectMaterialsAsync(Guid projectId) => Shell.Current.GoToAsync(NavigationRoutes.WithProject(NavigationRoutes.ProjectMaterials, projectId));
    public Task GoToMaterialCatalogAsync(Guid projectId) => Shell.Current.GoToAsync(NavigationRoutes.WithProject(NavigationRoutes.MaterialCatalog, projectId));
    public Task GoToNewMaterialAsync(Guid? projectId = null) => Shell.Current.GoToAsync(projectId.HasValue ? NavigationRoutes.WithProject(NavigationRoutes.NewMaterial, projectId.Value) : NavigationRoutes.NewMaterial);
    public Task GoToNewElementAsync(Guid projectId) => Shell.Current.GoToAsync(NavigationRoutes.WithProject(NavigationRoutes.NewElement, projectId));
    public Task GoToElementDetailsAsync(Guid elementId, bool replaceCurrent = false) => Shell.Current.GoToAsync(replaceCurrent ? NavigationRoutes.ReplaceWithElement(NavigationRoutes.ElementDetails, elementId) : NavigationRoutes.WithElement(NavigationRoutes.ElementDetails, elementId));
    public Task GoToEditElementAsync(Guid elementId) => Shell.Current.GoToAsync(NavigationRoutes.WithElement(NavigationRoutes.EditElement, elementId));
    public Task GoToNewPartAsync(Guid elementId) => Shell.Current.GoToAsync(NavigationRoutes.WithElement(NavigationRoutes.NewPart, elementId));
    public Task GoToEditPartAsync(Guid partId) => Shell.Current.GoToAsync(NavigationRoutes.WithPart(NavigationRoutes.EditPart, partId));
    public Task GoToEdgeBandingAsync(Guid partId) => Shell.Current.GoToAsync(NavigationRoutes.WithPart(NavigationRoutes.EdgeBanding, partId));
    public Task GoToNewEdgeBandAsync() => Shell.Current.GoToAsync(NavigationRoutes.NewEdgeBand);
    public Task ReturnFromPartAsync() => GoBackAsync();
    public Task GoToFinalPartsListAsync(Guid projectId) => Shell.Current.GoToAsync(NavigationRoutes.WithProject(NavigationRoutes.FinalPartsList, projectId));
    public Task GoToProductionOverviewAsync(Guid projectId) => Shell.Current.GoToAsync(NavigationRoutes.WithProject(NavigationRoutes.ProductionOverview, projectId));
    public Task GoBackAsync() => Shell.Current.GoToAsync("..");

    public Task<string?> ShowProjectActionsAsync(string projectName) =>
        Shell.Current.DisplayActionSheetAsync(projectName, "Odustani", null, "Preimenuj", "Obriši");

    public Task<string?> PromptForProjectNameAsync(string currentName) =>
        Shell.Current.DisplayPromptAsync("Preimenuj projekat", "Naziv", "Sačuvaj", "Otkaži", initialValue: currentName, maxLength: 120);

    public Task<string?> PromptForDocumentDisplayNameAsync() =>
        Shell.Current.DisplayPromptAsync("Podaci za dokumente", "Unesi naziv firme ili ime i prezime za zaglavlje PDF-a.", "Sačuvaj i izvezi", "Otkaži", maxLength: 120, placeholder: "Naziv firme / ime i prezime");

    public Task<bool> ConfirmDeleteProjectAsync(string projectName) =>
        Shell.Current.DisplayAlertAsync("Trajno obrisati projekat?", $"Projekat „{projectName}“, svi elementi i delovi biće trajno obrisani. Ova radnja se ne može poništiti.", "Trajno obriši", "Odustani");

    public Task<bool> ConfirmArchiveProjectAsync() =>
        Shell.Current.DisplayAlertAsync("Arhivirati projekat?", "Projekat možeš kasnije vratiti u aktivne.", "Arhiviraj", "Odustani");

    public Task ShowMessageAsync(string title, string message) => Shell.Current.DisplayAlertAsync(title, message, "U redu");
    public Task<bool> ConfirmRemoveMaterialAsync(string materialName) =>
        Shell.Current.DisplayAlertAsync("Ukloni iz projekta?", $"„{materialName}“ će ostati u katalogu materijala.", "Ukloni", "Odustani");
    public Task<bool> ConfirmDeleteElementAsync(int partCount)
    {
        var message = partCount > 0 ? $"Biće obrisano {partCount} delova iz ovog elementa." : string.Empty;
        return Shell.Current.DisplayAlertAsync("Trajno obrisati element?", $"{message} Ova radnja se ne može poništiti.", "Trajno obriši", "Odustani");
    }
    public Task<bool> ConfirmDeletePartAsync(string partName) =>
        Shell.Current.DisplayAlertAsync("Trajno obrisati deo?", $"Deo „{partName}“ biće trajno obrisan. Ova radnja se ne može poništiti.", "Trajno obriši", "Odustani");
    public async Task<int?> SelectMaterialAsync(IReadOnlyList<string> materialNames)
    {
        var cancel="Odustani";
        var selected=await Shell.Current.DisplayActionSheetAsync("Materijal",cancel,null,materialNames.ToArray());
        if(string.IsNullOrEmpty(selected)||selected==cancel)return null;
        for(var index=0;index<materialNames.Count;index++)if(materialNames[index]==selected)return index;
        return null;
    }
}
