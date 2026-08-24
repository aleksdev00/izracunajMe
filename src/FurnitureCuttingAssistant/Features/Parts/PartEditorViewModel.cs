using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FurnitureCuttingAssistant.Core.Application.Services;
using FurnitureCuttingAssistant.Core.Application.Validation;
using FurnitureCuttingAssistant.Core.Calculations;
using FurnitureCuttingAssistant.Core.Domain.Entities;
using FurnitureCuttingAssistant.Core.Domain.Enums;
using FurnitureCuttingAssistant.Features.Shared.Presentation;
using FurnitureCuttingAssistant.Features.EdgeBanding;
using FurnitureCuttingAssistant.Navigation;
using System.Collections.ObjectModel;

namespace FurnitureCuttingAssistant.Features.Parts;

public partial class PartEditorViewModel(
    IPartService parts,
    IFurnitureElementService elements,
    IMaterialService materials,
    IEdgeBandService edgeBands,
    IInternalDimensionCalculator internalDimensionCalculator,
    IAppNavigationService navigation) : ObservableObject
{
    private readonly PartDimensionCalculationSession calculationSession = new(internalDimensionCalculator);
    private Guid partId;
    private Guid elementId;
    private Guid projectId;
    private Guid selectedMaterialId;
    private bool initialized;
    private List<Material> projectMaterials=[];
    private readonly Dictionary<EdgeSide,EdgeBand> edgeSelections=[];
    private CancellationTokenSource? searchDelay;
    [ObservableProperty] private string pageTitle="Novi deo";
    [ObservableProperty] private string saveText="Sačuvaj deo";
    [ObservableProperty] private string name=string.Empty;
    [ObservableProperty] private string quantityText="1";
    [ObservableProperty] private string lengthText=string.Empty;
    [ObservableProperty] private string widthText=string.Empty;
    [ObservableProperty] private string note=string.Empty;
    [ObservableProperty] private string selectedMaterialName=string.Empty;
    [ObservableProperty] private string selectedMaterialMetadata=string.Empty;
    [ObservableProperty] private bool hasMaterial;
    [ObservableProperty] private bool hasProjectMaterials;
    [ObservableProperty] private string? nameError;
    [ObservableProperty] private string? quantityError;
    [ObservableProperty] private string? lengthError;
    [ObservableProperty] private string? widthError;
    [ObservableProperty] private string? materialError;
    [ObservableProperty] private string? errorMessage;
    [ObservableProperty] private bool isBusy;
    [ObservableProperty] private bool isLoading=true;
    [ObservableProperty] private bool isNotFound;
    [ObservableProperty] private string edgeBandSummary="Bez kanta";
    [ObservableProperty] private bool isEdgePickerOpen;
    [ObservableProperty] private string edgePickerTitle="Ivica";
    [ObservableProperty] private string edgeSearchText=string.Empty;
    [ObservableProperty] private EdgeBandPickerItem? selectedEdgeItem;
    private EdgeSide? activeEdge;
    public ObservableCollection<PartEdgeSelection> EdgeSelections{get;}=new(Enum.GetValues<EdgeSide>().Select(x=>new PartEdgeSelection(x)));
    public ObservableCollection<EdgeBandPickerItem> EdgePickerItems{get;}=[];
    [ObservableProperty] private bool isCalculationHelperVisible;
    [ObservableProperty] private bool applyToLength=true;
    [ObservableProperty] private string calculationExternalText=string.Empty;
    [ObservableProperty] private string calculationFirstThicknessText=string.Empty;
    [ObservableProperty] private string calculationSecondThicknessText=string.Empty;
    [ObservableProperty] private string calculationResultText="—";
    [ObservableProperty] private string? calculationError;
    private decimal? calculatedDimension;
    public string SelectedCalculationTargetText=>ApplyToLength?"Izabrano: Dužina":"Izabrano: Širina";
    partial void OnApplyToLengthChanged(bool value)=>OnPropertyChanged(nameof(SelectedCalculationTargetText));
    public bool IsEdit=>partId!=Guid.Empty;
    public bool HasContent=>!IsLoading&&!IsNotFound;
    partial void OnIsLoadingChanged(bool value)=>OnPropertyChanged(nameof(HasContent));
    partial void OnIsNotFoundChanged(bool value)=>OnPropertyChanged(nameof(HasContent));

    public async Task InitializeAsync(string? elementIdText,string? partIdText)
    {
        if(initialized)return;initialized=true;
        try
        {
            if(Guid.TryParse(partIdText,out partId))
            {
                OnPropertyChanged(nameof(IsEdit));
                PageTitle="Izmeni deo";SaveText="Sačuvaj izmene";
                var part=await parts.GetPartAsync(partId);if(part is null){await PartNotFoundAsync();return;}
                elementId=part.FurnitureElementId;
                var element=await elements.GetElementAsync(elementId);if(element is null){await PartNotFoundAsync();return;}
                projectId=element.ProjectId;
                Name=part.Name;QuantityText=part.Quantity.ToString();LengthText=NumericPresentation.Decimal(part.Length);WidthText=NumericPresentation.Decimal(part.Width);Note=part.Note??string.Empty;
                selectedMaterialId=part.MaterialId;
                await LoadMaterialsAsync();
                var selected=projectMaterials.FirstOrDefault(x=>x.Id==selectedMaterialId)??await materials.GetMaterialAsync(selectedMaterialId);
                if(selected is not null)SetSelectedMaterial(selected);
                foreach(var assignment in part.EdgeBandAssignments){var band=await edgeBands.GetEdgeBandAsync(assignment.EdgeBandId);if(band is not null)edgeSelections[assignment.Side]=band;}
                UpdateEdgeSelections();
            }
            else if(Guid.TryParse(elementIdText,out elementId))
            {
                var element=await elements.GetElementAsync(elementId);if(element is null){await PartNotFoundAsync();return;}
                projectId=element.ProjectId;await LoadMaterialsAsync();
            }
            else await PartNotFoundAsync();
        }
        catch{ErrorMessage="Deo nije moguće učitati.\nPokušaj ponovo.";}
        finally{IsLoading=false;}
    }

    public async Task RefreshAsync()
    {
        if(projectId!=Guid.Empty&&!IsBusy)await LoadMaterialsAsync();
        if(IsEdgePickerOpen&&!IsBusy)await LoadEdgePickerAsync();
    }

    [RelayCommand] private async Task ConfigureEdgeBandingAsync(EdgeSide side)
    {if(IsBusy)return;activeEdge=side;EdgePickerTitle=EdgeBandPresentation.EdgeTitle(side);EdgeSearchText=string.Empty;IsEdgePickerOpen=true;await LoadEdgePickerAsync();}
    [RelayCommand] private void SelectEdgeBand(EdgeBandPickerItem item){foreach(var option in EdgePickerItems)option.IsSelected=ReferenceEquals(option,item);SelectedEdgeItem=item;}
    [RelayCommand] private void ConfirmEdgeBand()
    {
        if(activeEdge is null||SelectedEdgeItem is null)return;
        var band=SelectedEdgeItem.Id.HasValue?EdgePickerItems.First(x=>x.Id==SelectedEdgeItem.Id).Band:null;
        if(band is null)edgeSelections.Remove(activeEdge.Value);else edgeSelections[activeEdge.Value]=band;
        UpdateEdgeSelections();CloseEdgePicker();
    }
    [RelayCommand] private void CloseEdgePicker(){IsEdgePickerOpen=false;activeEdge=null;}
    [RelayCommand] private Task CreateEdgeBandAsync()=>navigation.GoToNewEdgeBandAsync();
    [RelayCommand] private Task SearchEdgeBandsAsync()=>LoadEdgePickerAsync();
    partial void OnEdgeSearchTextChanged(string value){if(!IsEdgePickerOpen)return;searchDelay?.Cancel();searchDelay?.Dispose();searchDelay=new();_=DebouncedEdgeSearchAsync(searchDelay.Token);}
    private async Task DebouncedEdgeSearchAsync(CancellationToken ct){try{await Task.Delay(200,ct);await LoadEdgePickerAsync();}catch(OperationCanceledException){}}
    private async Task LoadEdgePickerAsync()
    {
        if(activeEdge is null)return;var current=edgeSelections.GetValueOrDefault(activeEdge.Value)?.Id;var list=await edgeBands.SearchEdgeBandsAsync(EdgeSearchText);
        if(current.HasValue&&list.All(x=>x.Id!=current)){var historical=await edgeBands.GetEdgeBandAsync(current.Value);if(historical is not null)list=list.Prepend(historical).ToArray();}
        EdgePickerItems.Clear();EdgePickerItems.Add(new(null,current is null));foreach(var band in list)EdgePickerItems.Add(new(band,current==band.Id));SelectedEdgeItem=EdgePickerItems.FirstOrDefault(x=>x.IsSelected)??EdgePickerItems[0];
    }
    private void UpdateEdgeSelections()
    {
        foreach(var row in EdgeSelections)row.Band=edgeSelections.GetValueOrDefault(row.Side);
        EdgeBandSummary=PartPresentation.EdgeSummary(edgeSelections.Keys.Select(x=>new EdgeBandAssignment{Side=x}));
    }

    [RelayCommand]
    private async Task SelectMaterialAsync()
    {
        if(!HasProjectMaterials){await navigation.GoToProjectMaterialsAsync(projectId);return;}
        var index=await navigation.SelectMaterialAsync(projectMaterials.Select(x=>x.Name).ToArray());
        if(index.HasValue)SetSelectedMaterial(projectMaterials[index.Value]);
    }

    [RelayCommand] private Task ManageMaterialsAsync()=>navigation.GoToProjectMaterialsAsync(projectId);

    [RelayCommand]
    private void OpenCalculationHelper()
    {
        IsCalculationHelperVisible=true;
        CalculationError=null;
        Recalculate();
    }

    [RelayCommand]
    private void CancelCalculation()
    {
        IsCalculationHelperVisible=false;
        CalculationError=null;
    }

    [RelayCommand]
    private void SelectCalculationTarget(string target)
    {
        ApplyToLength=!string.Equals(target,"Width",StringComparison.Ordinal);
    }

    [RelayCommand]
    private void ApplyCalculation()
    {
        Recalculate();
        if(!calculatedDimension.HasValue)return;
        var length=LengthText;
        var width=WidthText;
        PartDimensionCalculationSession.Apply(ApplyToLength?PartDimensionTarget.Length:PartDimensionTarget.Width,calculatedDimension.Value,ref length,ref width);
        LengthText=length;
        WidthText=width;
        if(ApplyToLength)LengthError=null;else WidthError=null;
        IsCalculationHelperVisible=false;
    }

    partial void OnCalculationExternalTextChanged(string value)=>Recalculate();
    partial void OnCalculationFirstThicknessTextChanged(string value)=>Recalculate();
    partial void OnCalculationSecondThicknessTextChanged(string value)=>Recalculate();

    private void Recalculate()
    {
        var result=calculationSession.Calculate(CalculationExternalText,CalculationFirstThicknessText,CalculationSecondThicknessText);
        calculatedDimension=result.IsSuccess?result.Value:null;
        CalculationResultText=result.IsSuccess?$"{NumericPresentation.Decimal(result.Value!.Value)} mm":"—";
        CalculationError=result.ErrorCode switch
        {
            CalculationErrorCode.MissingInput=>"Nedostaju podaci za izračunavanje.",
            CalculationErrorCode.NonPositiveInput=>"Sve mere moraju biti veće od 0.",
            CalculationErrorCode.NonPositiveResult=>"Nije moguće izračunati unutrašnju meru. Debljine su veće od dostupne mere.",
            _=>null
        };
    }

    [RelayCommand]
    private Task SaveAsync()=>SaveCoreAsync(false);

    [RelayCommand]
    private Task SaveAndAddNextAsync()=>SaveCoreAsync(true);

    [RelayCommand]
    private void IncrementQuantity()
    {
        QuantityText=PartQuantityAdjustment.Increment(QuantityText);
        QuantityError=null;
    }

    [RelayCommand]
    private void DecrementQuantity()
    {
        QuantityText=PartQuantityAdjustment.Decrement(QuantityText);QuantityError=null;
    }

    private async Task SaveCoreAsync(bool addNext)
    {
        if(IsBusy||IsLoading||IsNotFound)return;ClearErrors();
        var trimmedName=Name.Trim();var trimmedNote=Note.Trim();
        if(trimmedName.Length==0)NameError=PartPresentation.Message(ValidationErrorCode.PartNameRequired);
        if(!int.TryParse(QuantityText?.Trim(),out var quantity)||quantity<1)QuantityError=PartPresentation.Message(ValidationErrorCode.PartQuantityInvalid);
        if(!NumericPresentation.TryParseDecimal(LengthText,out var length)||length<=0)LengthError=PartPresentation.Message(ValidationErrorCode.PartLengthInvalid);
        if(!NumericPresentation.TryParseDecimal(WidthText,out var width)||width<=0)WidthError=PartPresentation.Message(ValidationErrorCode.PartWidthInvalid);
        if(selectedMaterialId==Guid.Empty)MaterialError=PartPresentation.Message(ValidationErrorCode.PartMaterialRequired);
        if(NameError is not null||QuantityError is not null||LengthError is not null||WidthError is not null||MaterialError is not null)return;
        IsBusy=true;
        try
        {
            var edit=new Part{FurnitureElementId=elementId,Name=trimmedName,Quantity=quantity,Length=length,Width=width,MaterialId=selectedMaterialId,Note=trimmedNote.Length==0?null:trimmedNote,ValueOrigin=PartValueOrigin.Manual,IsManuallyModified=false};
            var snapshot=edgeSelections.ToDictionary(x=>x.Key,x=>x.Value.Id);
            var result=IsEdit?await parts.UpdatePartWithEdgeBandsAsync(partId,edit,snapshot):await parts.CreatePartWithEdgeBandsAsync(edit,snapshot);
            if(result.IsSuccess)
            {
                if(addNext&&!IsEdit){PrepareNextPart();return;}
                await navigation.ReturnFromPartAsync();return;
            }
            ApplyValidation(result.Errors);
            if(result.ErrorCode==ApplicationErrorCode.NotFound){await PartNotFoundAsync();return;}
            if(string.IsNullOrEmpty(NameError)&&string.IsNullOrEmpty(QuantityError)&&string.IsNullOrEmpty(LengthError)&&string.IsNullOrEmpty(WidthError)&&string.IsNullOrEmpty(MaterialError))ErrorMessage="Deo nije sačuvan.\nPokušaj ponovo.";
        }
        catch{ErrorMessage="Deo nije sačuvan.\nPokušaj ponovo.";}
        finally{IsBusy=false;}
    }

    private void PrepareNextPart()
    {
        var next=FastPartEntryState.Next(selectedMaterialId);
        selectedMaterialId=next.MaterialId;Name=next.Name;QuantityText=next.QuantityText;LengthText=next.LengthText;WidthText=next.WidthText;Note=next.Note;
        edgeSelections.Clear();UpdateEdgeSelections();
        IsEdgePickerOpen=false;activeEdge=null;SelectedEdgeItem=null;EdgeSearchText=string.Empty;EdgePickerItems.Clear();
        IsCalculationHelperVisible=false;ApplyToLength=true;CalculationExternalText=string.Empty;CalculationFirstThicknessText=string.Empty;CalculationSecondThicknessText=string.Empty;CalculationResultText="—";CalculationError=null;calculatedDimension=null;
        ClearErrors();
    }

    [RelayCommand]
    private async Task DuplicateAsync()
    {
        if(!IsEdit||IsBusy)return;IsBusy=true;
        try{var result=await parts.DuplicatePartAsync(partId);if(result.IsSuccess)await navigation.ReturnFromPartAsync();else if(result.ErrorCode==ApplicationErrorCode.NotFound)await PartNotFoundAsync();else ErrorMessage="Deo nije dupliran.\nPokušaj ponovo.";}
        catch{ErrorMessage="Deo nije dupliran.\nPokušaj ponovo.";}finally{IsBusy=false;}
    }

    [RelayCommand]
    private async Task DeleteAsync()
    {
        if(!IsEdit||IsBusy||!await navigation.ConfirmDeletePartAsync(Name))return;IsBusy=true;
        try{var result=await parts.DeletePartAsync(partId);if(result.IsSuccess)await navigation.ReturnFromPartAsync();else if(result.ErrorCode==ApplicationErrorCode.NotFound)await PartNotFoundAsync();else ErrorMessage="Deo nije obrisan.\nPokušaj ponovo.";}
        catch{ErrorMessage="Deo nije obrisan.\nPokušaj ponovo.";}finally{IsBusy=false;}
    }

    private async Task LoadMaterialsAsync(){projectMaterials=(await materials.GetProjectMaterialsAsync(projectId)).ToList();HasProjectMaterials=projectMaterials.Count>0;}
    private void SetSelectedMaterial(Material material){selectedMaterialId=material.Id;SelectedMaterialName=material.Name;SelectedMaterialMetadata=PartPresentation.MaterialMetadata(material);HasMaterial=true;MaterialError=null;}
    private void ApplyValidation(IEnumerable<ValidationError> errors){NameError=PartPresentation.ValidationMessage(errors,ValidationErrorCode.PartNameRequired);QuantityError=PartPresentation.ValidationMessage(errors,ValidationErrorCode.PartQuantityInvalid);LengthError=PartPresentation.ValidationMessage(errors,ValidationErrorCode.PartLengthInvalid);WidthError=PartPresentation.ValidationMessage(errors,ValidationErrorCode.PartWidthInvalid);MaterialError=PartPresentation.ValidationMessage(errors,ValidationErrorCode.PartMaterialRequired);}
    private void ClearErrors()=>NameError=QuantityError=LengthError=WidthError=MaterialError=ErrorMessage=null;
    private async Task PartNotFoundAsync(){IsNotFound=true;ErrorMessage="Deo više ne postoji.";await navigation.ShowMessageAsync("Deo","Deo više ne postoji.");if(elementId!=Guid.Empty)await navigation.GoToElementDetailsAsync(elementId,true);else await navigation.GoToProjectsAsync();}
}
