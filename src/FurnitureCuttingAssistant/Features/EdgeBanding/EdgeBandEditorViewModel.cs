using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FurnitureCuttingAssistant.Core.Application.Services;
using FurnitureCuttingAssistant.Core.Application.Validation;
using FurnitureCuttingAssistant.Core.Domain.Entities;
using FurnitureCuttingAssistant.Core.Domain.Enums;
using FurnitureCuttingAssistant.Features.Shared.Presentation;
using FurnitureCuttingAssistant.Navigation;

namespace FurnitureCuttingAssistant.Features.EdgeBanding;
public partial class EdgeBandEditorViewModel:ObservableObject, IUnsavedChanges
{
    bool saved;
    public bool HasUnsavedChanges=>!saved&&(!string.IsNullOrEmpty(Name)||!string.IsNullOrEmpty(Code)||SelectedType is not null||!string.IsNullOrEmpty(ThicknessText));
    public bool IsCriticalOperationInProgress=>IsBusy;
    readonly IEdgeBandService edgeBands;readonly IAppNavigationService navigation;
    public IReadOnlyList<EdgeBandTypeOption> Types{get;}=Enum.GetValues<EdgeBandType>().Select(x=>new EdgeBandTypeOption(EdgeBandPresentation.TypeName(x),x)).ToArray();
    [ObservableProperty] string name=string.Empty;[ObservableProperty] string code=string.Empty;[ObservableProperty] EdgeBandTypeOption? selectedType;[ObservableProperty] string thicknessText=string.Empty;
    [ObservableProperty] string? nameError;[ObservableProperty] string? typeError;[ObservableProperty] string? thicknessError;[ObservableProperty] string? errorMessage;[ObservableProperty] bool isBusy;
    public EdgeBandEditorViewModel(IEdgeBandService edgeBands,IAppNavigationService navigation){this.edgeBands=edgeBands;this.navigation=navigation;}
    [RelayCommand] async Task SaveAsync()
    {
        if(IsBusy)return;NameError=TypeError=ThicknessError=ErrorMessage=null;var cleanName=Name.Trim();var cleanCode=Code.Trim();
        if(cleanName.Length==0)NameError="Unesi naziv kanta.";if(SelectedType is null)TypeError="Izaberi tip kanta.";if(!NumericPresentation.TryParseDecimal(ThicknessText,out var thickness)||thickness<=0)ThicknessError="Debljina kanta mora biti veća od 0.";if(NameError is not null||TypeError is not null||ThicknessError is not null)return;
        IsBusy=true;try{var result=await edgeBands.CreateEdgeBandAsync(new EdgeBand{Name=cleanName,Code=cleanCode.Length==0?null:cleanCode,Type=SelectedType!.Value,Thickness=thickness,IsCustom=true});if(result.IsSuccess){saved=true;await navigation.GoBackAsync();return;}NameError=EdgeBandPresentation.ValidationMessage(result.Errors,ValidationErrorCode.EdgeBandNameRequired);ThicknessError=EdgeBandPresentation.ValidationMessage(result.Errors,ValidationErrorCode.EdgeBandThicknessInvalid);if(NameError is null&&ThicknessError is null)ErrorMessage="Kant nije sačuvan.\nPokušaj ponovo.";}catch{ErrorMessage="Kant nije sačuvan.\nPokušaj ponovo.";}finally{IsBusy=false;}
    }
}
