using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FurnitureCuttingAssistant.Core.Application.Services;
using FurnitureCuttingAssistant.Core.Domain.Entities;
using FurnitureCuttingAssistant.Navigation;

namespace FurnitureCuttingAssistant.Features.Elements;

public partial class ElementDetailsViewModel(
    IFurnitureElementService elements,
    IPartService parts,
    IAppNavigationService navigation) : ObservableObject
{
    private Guid elementId;
    private FurnitureElement? element;
    [ObservableProperty] private string title = "Element";
    [ObservableProperty] private string dimensionsText = string.Empty;
    [ObservableProperty] private string? note;
    [ObservableProperty] private bool hasNote;
    [ObservableProperty] private bool isBusy;
    [ObservableProperty] private bool isLoading = true;
    [ObservableProperty] private bool isNotFound;
    [ObservableProperty] private string? errorMessage;
    public bool HasContent => element is not null && !IsLoading && !IsNotFound;
    partial void OnIsLoadingChanged(bool value) => OnPropertyChanged(nameof(HasContent));
    partial void OnIsNotFoundChanged(bool value) => OnPropertyChanged(nameof(HasContent));

    public async Task InitializeAsync(string? id)
    {
        if (!Guid.TryParse(id, out elementId)) { await ShowNotFoundAsync(); return; }
        await LoadAsync();
    }

    [RelayCommand]
    public async Task LoadAsync()
    {
        if (IsBusy || elementId == Guid.Empty) return;
        IsBusy = true; IsLoading = element is null; ErrorMessage = null;
        try
        {
            element = await elements.GetElementAsync(elementId);
            if (element is null) { await ShowNotFoundAsync(); return; }
            Title = element.Name;
            DimensionsText = ElementPresentation.Dimensions(element.Width!.Value, element.Height!.Value, element.Depth!.Value);
            Note = element.Note; HasNote = !string.IsNullOrWhiteSpace(Note); IsNotFound = false;
            OnPropertyChanged(nameof(HasContent));
        }
        catch { ErrorMessage = "Element nije moguće učitati.\nPokušaj ponovo."; }
        finally { IsBusy = false; IsLoading = false; }
    }

    [RelayCommand] private Task EditAsync() => element is null ? Task.CompletedTask : navigation.GoToEditElementAsync(element.Id);

    [RelayCommand]
    private async Task DeleteAsync()
    {
        if (element is null || IsBusy) return;
        int partCount;
        try { partCount = (await parts.GetPartsAsync(element.Id)).Count; }
        catch { ErrorMessage = "Element nije obrisan.\nPokušaj ponovo."; return; }
        if (!await navigation.ConfirmDeleteElementAsync(partCount)) return;
        IsBusy = true;
        try
        {
            var result = await elements.DeleteElementAsync(element.Id);
            if (result.IsSuccess) await navigation.GoBackAsync();
            else ErrorMessage = "Element nije obrisan.\nPokušaj ponovo.";
        }
        catch { ErrorMessage = "Element nije obrisan.\nPokušaj ponovo."; }
        finally { IsBusy = false; }
    }

    [RelayCommand] private Task BackAsync() => navigation.GoBackAsync();
    private async Task ShowNotFoundAsync()
    {
        element = null; IsNotFound = true; IsLoading = false; ErrorMessage = "Element više ne postoji."; OnPropertyChanged(nameof(HasContent));
        await navigation.ShowMessageAsync("Element", "Element više ne postoji.");
        await navigation.GoToProjectsAsync();
    }
}
