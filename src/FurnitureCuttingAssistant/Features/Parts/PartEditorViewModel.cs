using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FurnitureCuttingAssistant.Core.Application.Services;
using FurnitureCuttingAssistant.Core.Application.Validation;
using FurnitureCuttingAssistant.Core.Calculations;
using FurnitureCuttingAssistant.Core.Domain.Entities;
using FurnitureCuttingAssistant.Core.Domain.Enums;
using FurnitureCuttingAssistant.Features.Shared.Presentation;
using FurnitureCuttingAssistant.Navigation;

namespace FurnitureCuttingAssistant.Features.Parts;

public partial class PartEditorViewModel(
    IPartService parts,
    IFurnitureElementService elements,
    IMaterialService materials,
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
                EdgeBandSummary=PartPresentation.EdgeSummary(part.EdgeBandAssignments);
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
        if(partId!=Guid.Empty&&!IsBusy)
        {
            var part=await parts.GetPartAsync(partId);
            if(part is not null)EdgeBandSummary=PartPresentation.EdgeSummary(part.EdgeBandAssignments);
        }
    }

    [RelayCommand] private Task ConfigureEdgeBandingAsync()=>partId==Guid.Empty?Task.CompletedTask:navigation.GoToEdgeBandingAsync(partId);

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
    private async Task SaveAsync()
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
            var result=IsEdit?await parts.UpdatePartAsync(partId,edit):await parts.CreatePartAsync(edit);
            if(result.IsSuccess){await navigation.GoToElementAfterPartAsync(elementId);return;}
            ApplyValidation(result.Errors);
            if(result.ErrorCode==ApplicationErrorCode.NotFound){await PartNotFoundAsync();return;}
            if(string.IsNullOrEmpty(NameError)&&string.IsNullOrEmpty(QuantityError)&&string.IsNullOrEmpty(LengthError)&&string.IsNullOrEmpty(WidthError)&&string.IsNullOrEmpty(MaterialError))ErrorMessage="Deo nije sačuvan.\nPokušaj ponovo.";
        }
        catch{ErrorMessage="Deo nije sačuvan.\nPokušaj ponovo.";}
        finally{IsBusy=false;}
    }

    [RelayCommand]
    private async Task DuplicateAsync()
    {
        if(!IsEdit||IsBusy)return;IsBusy=true;
        try{var result=await parts.DuplicatePartAsync(partId);if(result.IsSuccess)await navigation.GoToElementAfterPartAsync(elementId);else if(result.ErrorCode==ApplicationErrorCode.NotFound)await PartNotFoundAsync();else ErrorMessage="Deo nije dupliran.\nPokušaj ponovo.";}
        catch{ErrorMessage="Deo nije dupliran.\nPokušaj ponovo.";}finally{IsBusy=false;}
    }

    [RelayCommand]
    private async Task DeleteAsync()
    {
        if(!IsEdit||IsBusy||!await navigation.ConfirmDeletePartAsync(Name))return;IsBusy=true;
        try{var result=await parts.DeletePartAsync(partId);if(result.IsSuccess)await navigation.GoToElementAfterPartAsync(elementId);else if(result.ErrorCode==ApplicationErrorCode.NotFound)await PartNotFoundAsync();else ErrorMessage="Deo nije obrisan.\nPokušaj ponovo.";}
        catch{ErrorMessage="Deo nije obrisan.\nPokušaj ponovo.";}finally{IsBusy=false;}
    }

    private async Task LoadMaterialsAsync(){projectMaterials=(await materials.GetProjectMaterialsAsync(projectId)).ToList();HasProjectMaterials=projectMaterials.Count>0;}
    private void SetSelectedMaterial(Material material){selectedMaterialId=material.Id;SelectedMaterialName=material.Name;SelectedMaterialMetadata=PartPresentation.MaterialMetadata(material);HasMaterial=true;MaterialError=null;}
    private void ApplyValidation(IEnumerable<ValidationError> errors){NameError=PartPresentation.ValidationMessage(errors,ValidationErrorCode.PartNameRequired);QuantityError=PartPresentation.ValidationMessage(errors,ValidationErrorCode.PartQuantityInvalid);LengthError=PartPresentation.ValidationMessage(errors,ValidationErrorCode.PartLengthInvalid);WidthError=PartPresentation.ValidationMessage(errors,ValidationErrorCode.PartWidthInvalid);MaterialError=PartPresentation.ValidationMessage(errors,ValidationErrorCode.PartMaterialRequired);}
    private void ClearErrors()=>NameError=QuantityError=LengthError=WidthError=MaterialError=ErrorMessage=null;
    private async Task PartNotFoundAsync(){IsNotFound=true;ErrorMessage="Deo više ne postoji.";await navigation.ShowMessageAsync("Deo","Deo više ne postoji.");if(elementId!=Guid.Empty)await navigation.GoToElementDetailsAsync(elementId,true);else await navigation.GoToProjectsAsync();}
}
