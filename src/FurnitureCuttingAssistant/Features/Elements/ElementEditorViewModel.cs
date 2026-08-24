using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FurnitureCuttingAssistant.Core.Application.Services;
using FurnitureCuttingAssistant.Core.Application.Validation;
using FurnitureCuttingAssistant.Core.Domain.Entities;
using FurnitureCuttingAssistant.Features.Shared.Presentation;
using FurnitureCuttingAssistant.Navigation;

namespace FurnitureCuttingAssistant.Features.Elements;

public partial class ElementEditorViewModel(
    IFurnitureElementService elements,
    IProjectService projects,
    IAppNavigationService navigation) : ObservableObject, IUnsavedChanges
{
    private readonly DirtyStateTracker dirty = new();
    private bool dirtyInitialized;
    public bool HasUnsavedChanges => dirtyInitialized && dirty.IsDirty(Fingerprint());
    public bool IsCriticalOperationInProgress => IsBusy;
    private Guid projectId;
    private Guid elementId;
    private bool initialized;
    [ObservableProperty] private string pageTitle = "Novi element";
    [ObservableProperty] private string actionText = "Kreiraj element";
    [ObservableProperty] private string name = string.Empty;
    [ObservableProperty] private string widthText = string.Empty;
    [ObservableProperty] private string heightText = string.Empty;
    [ObservableProperty] private string depthText = string.Empty;
    [ObservableProperty] private string note = string.Empty;
    [ObservableProperty] private string? nameError;
    [ObservableProperty] private string? widthError;
    [ObservableProperty] private string? heightError;
    [ObservableProperty] private string? depthError;
    [ObservableProperty] private string? errorMessage;
    [ObservableProperty] private bool isBusy;
    [ObservableProperty] private bool isLoading = true;
    [ObservableProperty] private bool isNotFound;
    [ObservableProperty] private string? dimensionsPreview;
    public bool IsEdit => elementId != Guid.Empty;
    public bool HasPreview => DimensionsPreview is not null;
    public bool HasContent => !IsLoading && !IsNotFound;

    partial void OnWidthTextChanged(string value) => UpdatePreview();
    partial void OnHeightTextChanged(string value) => UpdatePreview();
    partial void OnDepthTextChanged(string value) => UpdatePreview();
    partial void OnDimensionsPreviewChanged(string? value) => OnPropertyChanged(nameof(HasPreview));
    partial void OnIsLoadingChanged(bool value) => OnPropertyChanged(nameof(HasContent));
    partial void OnIsNotFoundChanged(bool value) => OnPropertyChanged(nameof(HasContent));

    public async Task InitializeAsync(string? projectIdText, string? elementIdText)
    {
        if (initialized) return;
        initialized = true;
        IsLoading = true;
        try
        {
            if (Guid.TryParse(elementIdText, out elementId))
            {
                PageTitle = "Izmeni element"; ActionText = "Sačuvaj izmene";
                var element = await elements.GetElementAsync(elementId);
                if (element is null) { await ShowElementNotFoundAsync(); return; }
                projectId = element.ProjectId; Name = element.Name; Note = element.Note ?? string.Empty;
                WidthText = NumericPresentation.Decimal(element.Width!.Value);
                HeightText = NumericPresentation.Decimal(element.Height!.Value);
                DepthText = element.Depth.HasValue ? NumericPresentation.Decimal(element.Depth.Value) : string.Empty;
            }
            else if (Guid.TryParse(projectIdText, out projectId))
            {
                if (await projects.GetProjectAsync(projectId) is null)
                {
                    IsNotFound = true;
                    await navigation.ShowMessageAsync("Projekat", "Projekat više ne postoji.");
                    await navigation.GoToProjectsAsync();
                }
            }
            else
            {
                IsNotFound = true;
                await navigation.GoToProjectsAsync();
            }
        }
        catch { ErrorMessage = "Element nije moguće učitati.\nPokušaj ponovo."; }
        finally { IsLoading = false; dirty.Accept(Fingerprint()); dirtyInitialized = true; }
    }

    [RelayCommand]
    private async Task SaveAsync()
    {
        if (IsBusy || IsLoading || IsNotFound) return;
        ClearErrors();
        var trimmedName = Name.Trim(); var trimmedNote = Note.Trim();
        if (trimmedName.Length == 0) NameError = "Unesi naziv elementa.";
        var widthValid = ElementPresentation.TryParseDimension(WidthText, out var width) && width > 0;
        var heightValid = ElementPresentation.TryParseDimension(HeightText, out var height) && height > 0;
        var hasDepth = !string.IsNullOrWhiteSpace(DepthText);
        decimal depth = default;
        var depthValid = !hasDepth || ElementPresentation.TryParseDimension(DepthText, out depth) && depth > 0;
        if (!widthValid) WidthError = "Širina mora biti veća od 0.";
        if (!heightValid) HeightError = "Visina mora biti veća od 0.";
        if (!depthValid) DepthError = "Dubina mora biti veća od 0.";
        if (NameError is not null || WidthError is not null || HeightError is not null || DepthError is not null) return;
        IsBusy = true;
        try
        {
            var edit = new FurnitureElement { ProjectId = projectId, Name = trimmedName, Width = width, Height = height, Depth = hasDepth ? depth : null, Note = trimmedNote.Length == 0 ? null : trimmedNote };
            var result = IsEdit ? await elements.UpdateElementAsync(elementId, edit) : await elements.CreateElementAsync(edit);
            if (result.IsSuccess)
            {
                dirty.Accept(Fingerprint());
                if (IsEdit) await navigation.GoBackAsync();
                else await navigation.GoToElementDetailsAsync(result.Value!.Id, true);
                return;
            }
            NameError = ElementPresentation.ValidationMessage(result.Errors, ValidationErrorCode.ElementNameRequired);
            WidthError = ElementPresentation.ValidationMessage(result.Errors, ValidationErrorCode.ElementWidthInvalid);
            HeightError = ElementPresentation.ValidationMessage(result.Errors, ValidationErrorCode.ElementHeightInvalid);
            DepthError = ElementPresentation.ValidationMessage(result.Errors, ValidationErrorCode.ElementDepthInvalid);
            if (NameError is null && WidthError is null && HeightError is null && DepthError is null) ErrorMessage = "Element nije sačuvan.\nPokušaj ponovo.";
        }
        catch { ErrorMessage = "Element nije sačuvan.\nPokušaj ponovo."; }
        finally { IsBusy = false; }
    }

    [RelayCommand] private Task BackAsync() => navigation.GoBackAsync();

    private void UpdatePreview()
    {
        if (!ElementPresentation.TryParseDimension(WidthText, out var w) || w <= 0 ||
            !ElementPresentation.TryParseDimension(HeightText, out var h) || h <= 0)
        {
            DimensionsPreview = null;
            return;
        }
        DimensionsPreview = string.IsNullOrWhiteSpace(DepthText)
            ? ElementPresentation.Dimensions(w, h)
            : ElementPresentation.TryParseDimension(DepthText, out var d) && d > 0
                ? ElementPresentation.Dimensions(w, h, d)
                : null;
    }

    private void ClearErrors() => NameError = WidthError = HeightError = DepthError = ErrorMessage = null;
    private string Fingerprint() => $"{Name}\u001f{WidthText}\u001f{HeightText}\u001f{DepthText}\u001f{Note}";
    private async Task ShowElementNotFoundAsync()
    {
        IsNotFound = true;
        await navigation.ShowMessageAsync("Element", "Element više ne postoji.");
        await navigation.GoToProjectsAsync();
    }
}
