using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FurnitureCuttingAssistant.Core.Application.Services;
using FurnitureCuttingAssistant.Core.Domain.Entities;
using FurnitureCuttingAssistant.Features.Parts;
using FurnitureCuttingAssistant.Navigation;

namespace FurnitureCuttingAssistant.Features.Elements;

public partial class ElementDetailsViewModel(
    IFurnitureElementService elements,
    IPartService parts,
    IMaterialService materials,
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
    [ObservableProperty] private string differentPartsText="0 različitih delova";
    [ObservableProperty] private string totalPiecesText="0 komada ukupno";
    [ObservableProperty] private bool hasParts;
    public ObservableCollection<PartCardModel> PartItems { get; }=[];
    public bool IsPartsEmpty=>!HasParts;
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
            DimensionsText = ElementPresentation.Dimensions(element.Width!.Value, element.Height!.Value, element.Depth);
            Note = element.Note; HasNote = !string.IsNullOrWhiteSpace(Note); IsNotFound = false;
            var loadedParts=await parts.GetPartsAsync(element.Id);
            var materialMap=(await materials.GetProjectMaterialsAsync(element.ProjectId)).ToDictionary(x=>x.Id);
            foreach(var materialId in loadedParts.Select(x=>x.MaterialId).Distinct().Where(x=>!materialMap.ContainsKey(x)))
            {
                var historical=await materials.GetMaterialAsync(materialId);if(historical is not null)materialMap[historical.Id]=historical;
            }
            PartItems.Clear();foreach(var part in loadedParts)PartItems.Add(PartCardModel.From(part,materialMap.GetValueOrDefault(part.MaterialId)));
            HasParts=PartItems.Count>0;OnPropertyChanged(nameof(IsPartsEmpty));
            DifferentPartsText=PartItems.Count==1?"1 različit deo":$"{PartItems.Count} različitih delova";
            var total=loadedParts.Sum(x=>x.Quantity);TotalPiecesText=total==1?"1 komad ukupno":$"{total} komada ukupno";
            OnPropertyChanged(nameof(HasContent));
        }
        catch { ErrorMessage = "Element nije moguće učitati.\nPokušaj ponovo."; }
        finally { IsBusy = false; IsLoading = false; }
    }

    [RelayCommand] private Task EditAsync() => element is null ? Task.CompletedTask : navigation.GoToEditElementAsync(element.Id);
    [RelayCommand] private Task AddPartAsync()=>element is null?Task.CompletedTask:navigation.GoToNewPartAsync(element.Id);
    [RelayCommand] private Task EditPartAsync(PartCardModel item)=>navigation.GoToEditPartAsync(item.Id);

    [RelayCommand]
    private async Task DuplicatePartAsync(PartCardModel item)
    {
        if(IsBusy)return;
        IsBusy=true;ErrorMessage=null;
        try
        {
            var result=await parts.DuplicatePartAsync(item.Id);
            if(result.IsSuccess){IsBusy=false;await LoadAsync();}
            else ErrorMessage="Deo nije dupliran.\nPokušaj ponovo.";
        }
        catch{ErrorMessage="Deo nije dupliran.\nPokušaj ponovo.";}
        finally{IsBusy=false;}
    }

    [RelayCommand]
    private async Task DuplicateAsync()
    {
        if (element is null || IsBusy) return;
        IsBusy = true; ErrorMessage = null;
        try { var result = await elements.DuplicateElementAsync(element.Id); if (result.IsSuccess) await navigation.GoBackAsync(); else ErrorMessage = "Element nije dupliran.\nPokušaj ponovo."; }
        catch { ErrorMessage = "Element nije dupliran.\nPokušaj ponovo."; }
        finally { IsBusy = false; }
    }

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
