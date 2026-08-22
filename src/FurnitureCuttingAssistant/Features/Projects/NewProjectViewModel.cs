using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FurnitureCuttingAssistant.Core.Application.Services;
using FurnitureCuttingAssistant.Core.Domain.Entities;
using FurnitureCuttingAssistant.Navigation;

namespace FurnitureCuttingAssistant.Features.Projects;

public partial class NewProjectViewModel(IProjectService projects, IAppNavigationService navigation) : ObservableObject
{
    [ObservableProperty] private string name = string.Empty;
    [ObservableProperty] private string note = string.Empty;
    [ObservableProperty] private string? nameError;
    [ObservableProperty] private string? errorMessage;
    [ObservableProperty] private bool isBusy;

    partial void OnNameChanged(string value) { if (NameError is not null) NameError = null; }

    [RelayCommand]
    private async Task CreateAsync()
    {
        if (IsBusy) return;
        NameError = ErrorMessage = null;
        var trimmedName = Name.Trim();
        if (trimmedName.Length == 0) { NameError = ProjectPresentation.NameRequiredMessage; return; }
        IsBusy = true;
        try
        {
            var result = await projects.CreateProjectAsync(new Project { Name = trimmedName, Note = string.IsNullOrWhiteSpace(Note) ? null : Note.Trim() });
            if (result.IsSuccess) await navigation.GoToProjectDetailsAsync(result.Value!.Id, true);
            else if ((NameError = ProjectPresentation.ValidationMessage(result.Errors)) is null) ErrorMessage = "Projekat nije sačuvan. Pokušaj ponovo.";
        }
        catch { ErrorMessage = "Projekat nije sačuvan. Pokušaj ponovo."; }
        finally { IsBusy = false; }
    }
}
