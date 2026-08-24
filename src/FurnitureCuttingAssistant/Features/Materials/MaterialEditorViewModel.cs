using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FurnitureCuttingAssistant.Core.Application.Services;
using FurnitureCuttingAssistant.Core.Application.Validation;
using FurnitureCuttingAssistant.Core.Domain.Entities;
using FurnitureCuttingAssistant.Core.Domain.Enums;
using FurnitureCuttingAssistant.Navigation;
using FurnitureCuttingAssistant.Features.Shared.Presentation;

namespace FurnitureCuttingAssistant.Features.Materials;

public partial class MaterialEditorViewModel : ObservableObject, IUnsavedChanges
{
    private readonly DirtyStateTracker dirty = InitializedDirty();
    private static DirtyStateTracker InitializedDirty() { var value = new DirtyStateTracker(); value.Accept("\u001f\u001f\u001f"); return value; }
    public bool HasUnsavedChanges => dirty.IsDirty($"{Name}\u001f{Code}\u001f{SelectedType?.Value}\u001f{ThicknessText}");
    public bool IsCriticalOperationInProgress => IsBusy;
    private readonly IMaterialService materials;
    private readonly IAppNavigationService navigation;
    public IReadOnlyList<MaterialTypeOption> Types { get; } = Enum.GetValues<MaterialType>().Select(x => new MaterialTypeOption(MaterialPresentation.TypeName(x), x)).ToArray();
    [ObservableProperty] private string name = string.Empty;
    [ObservableProperty] private string code = string.Empty;
    [ObservableProperty] private MaterialTypeOption? selectedType;
    [ObservableProperty] private string thicknessText = string.Empty;
    [ObservableProperty] private string? nameError;
    [ObservableProperty] private string? typeError;
    [ObservableProperty] private string? thicknessError;
    [ObservableProperty] private string? errorMessage;
    [ObservableProperty] private bool isBusy;

    public MaterialEditorViewModel(IMaterialService materials, IAppNavigationService navigation)
    {
        this.materials = materials; this.navigation = navigation;
    }

    [RelayCommand]
    private async Task SaveAsync()
    {
        if (IsBusy) return;
        ClearErrors();
        var trimmedName = Name.Trim(); var trimmedCode = Code.Trim();
        if (string.IsNullOrWhiteSpace(trimmedName)) NameError = "Unesi naziv materijala.";
        if (SelectedType is null) TypeError = "Izaberi tip materijala.";
        if (!MaterialPresentation.TryParseThickness(ThicknessText, out var thickness) || thickness <= 0) ThicknessError = "Debljina mora biti veća od 0.";
        if (NameError is not null || TypeError is not null || ThicknessError is not null) return;
        IsBusy = true;
        try
        {
            var result = await materials.CreateMaterialAsync(new Material { Name = trimmedName, Code = string.IsNullOrEmpty(trimmedCode) ? null : trimmedCode, Type = SelectedType!.Value, Thickness = thickness, IsCustom = true });
            if (result.IsSuccess) { dirty.Accept($"{Name}\u001f{Code}\u001f{SelectedType?.Value}\u001f{ThicknessText}"); await navigation.GoBackAsync(); return; }
            NameError = MaterialPresentation.ValidationMessage(result.Errors, ValidationErrorCode.MaterialNameRequired);
            ThicknessError = MaterialPresentation.ValidationMessage(result.Errors, ValidationErrorCode.MaterialThicknessInvalid);
            if (NameError is null && ThicknessError is null) ErrorMessage = "Materijal nije sačuvan.\nPokušaj ponovo.";
        }
        catch { ErrorMessage = "Materijal nije sačuvan.\nPokušaj ponovo."; }
        finally { IsBusy = false; }
    }
    private void ClearErrors() { NameError = TypeError = ThicknessError = ErrorMessage = null; }
}
