using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FurnitureCuttingAssistant.Core.Application.Services;
using FurnitureCuttingAssistant.Core.Domain.Entities;
using FurnitureCuttingAssistant.Core.Domain.Enums;
using FurnitureCuttingAssistant.Features.Parts;
using FurnitureCuttingAssistant.Features.Shared.Presentation;
using FurnitureCuttingAssistant.Navigation;

namespace FurnitureCuttingAssistant.Features.EdgeBanding;

public partial class EdgeBandingViewModel(IPartService parts,IMaterialService materials,IEdgeBandService edgeBands,IAppNavigationService navigation):ObservableObject
{
    readonly Dictionary<EdgeSide,EdgeBandAssignment> assignments=[];Guid partId;bool initialized;CancellationTokenSource? searchDelay;
    [ObservableProperty] string title="Kantovanje";[ObservableProperty] string partSummary=string.Empty;[ObservableProperty] string materialSummary=string.Empty;[ObservableProperty] string dimensionsText=string.Empty;
    [ObservableProperty] string lengthText=string.Empty;[ObservableProperty] string widthText=string.Empty;[ObservableProperty] string selectedEdgesText="Obeležene ivice: nijedna.";[ObservableProperty] string assignmentDetailsText="Bez kanta";
    [ObservableProperty] bool topSelected;[ObservableProperty] bool rightSelected;[ObservableProperty] bool bottomSelected;[ObservableProperty] bool leftSelected;[ObservableProperty] EdgeSide? activeEdge;
    [ObservableProperty] bool isPickerOpen;[ObservableProperty] string pickerTitle="Ivica";[ObservableProperty] string searchText=string.Empty;[ObservableProperty] EdgeBandPickerItem? selectedItem;
    [ObservableProperty] bool isBusy;[ObservableProperty] bool isLoading=true;[ObservableProperty] bool isNotFound;[ObservableProperty] string? errorMessage;
    public ObservableCollection<EdgeBandPickerItem> PickerItems{get;}=[];
    public bool HasContent=>!IsLoading&&!IsNotFound;partial void OnIsLoadingChanged(bool value)=>OnPropertyChanged(nameof(HasContent));partial void OnIsNotFoundChanged(bool value)=>OnPropertyChanged(nameof(HasContent));

    public async Task InitializeAsync(string? id){if(initialized)return;initialized=true;if(!Guid.TryParse(id,out partId)){await NotFoundAsync();return;}await LoadAsync();}
    public async Task RefreshAsync(){if(partId==Guid.Empty||IsBusy)return;await LoadAsync(false);if(IsPickerOpen)await LoadPickerAsync();}
    async Task LoadAsync(bool showLoading=true)
    {
        if(showLoading)IsLoading=true;ErrorMessage=null;
        try
        {
            var part=await parts.GetPartAsync(partId);if(part is null){await NotFoundAsync();return;}
            var material=await materials.GetMaterialAsync(part.MaterialId);Title=$"Kantovanje — {part.Name}";PartSummary=$"{part.Name} ×{part.Quantity}";
            MaterialSummary=material is null?"Materijal nije dostupan":string.Join(" · ",new[]{string.IsNullOrWhiteSpace(material.Code)?material.Name:material.Code,NumericPresentation.Decimal(material.Thickness)+" mm"});
            LengthText=NumericPresentation.Decimal(part.Length);WidthText=NumericPresentation.Decimal(part.Width);DimensionsText=PartPresentation.Dimensions(part.Length,part.Width);
            assignments.Clear();foreach(var a in await edgeBands.GetAssignmentsAsync(partId))assignments[a.Side]=a;await UpdateBoardAsync();IsNotFound=false;
        }
        catch{ErrorMessage="Kantovanje nije moguće učitati.\nPokušaj ponovo.";}
        finally{IsLoading=false;}
    }
    async Task UpdateBoardAsync()
    {
        TopSelected=assignments.ContainsKey(EdgeSide.Top);RightSelected=assignments.ContainsKey(EdgeSide.Right);BottomSelected=assignments.ContainsKey(EdgeSide.Bottom);LeftSelected=assignments.ContainsKey(EdgeSide.Left);
        var ordered=new[]{EdgeSide.Top,EdgeSide.Right,EdgeSide.Bottom,EdgeSide.Left}.Where(assignments.ContainsKey).ToArray();SelectedEdgesText=ordered.Length==0?"Obeležene ivice: nijedna.":$"Obeležene ivice: {string.Join(", ",ordered.Select(EdgeBandPresentation.SideName))}.";
        var details=new List<string>();foreach(var side in ordered){var band=await edgeBands.GetEdgeBandAsync(assignments[side].EdgeBandId);details.Add($"{EdgeBandPresentation.SideName(side)}: {band?.Name??"Nepoznat kant"}");}AssignmentDetailsText=details.Count==0?"Bez kanta":string.Join(" · ",details);
    }
    [RelayCommand] async Task EdgeTappedAsync(EdgeSide side){if(IsBusy)return;ActiveEdge=side;PickerTitle=EdgeBandPresentation.EdgeTitle(side);SearchText=string.Empty;IsPickerOpen=true;await LoadPickerAsync();}
    [RelayCommand] async Task SearchAsync()=>await LoadPickerAsync();
    partial void OnSearchTextChanged(string value){if(!IsPickerOpen)return;searchDelay?.Cancel();searchDelay?.Dispose();searchDelay=new();_=DebouncedSearchAsync(searchDelay.Token);}
    async Task DebouncedSearchAsync(CancellationToken ct){try{await Task.Delay(200,ct);await LoadPickerAsync();}catch(OperationCanceledException){}}
    async Task LoadPickerAsync()
    {
        if(ActiveEdge is null)return;var current=assignments.GetValueOrDefault(ActiveEdge.Value)?.EdgeBandId;var list=await edgeBands.SearchEdgeBandsAsync(SearchText);
        if(current.HasValue&&list.All(x=>x.Id!=current.Value)){var historical=await edgeBands.GetEdgeBandAsync(current.Value);if(historical is not null)list=list.Prepend(historical).ToArray();}
        PickerItems.Clear();PickerItems.Add(new(null,current is null));foreach(var band in list)PickerItems.Add(new(band,current==band.Id));SelectedItem=PickerItems.FirstOrDefault(x=>x.IsSelected)??PickerItems[0];
    }
    [RelayCommand] void Select(EdgeBandPickerItem item){foreach(var option in PickerItems)option.IsSelected=ReferenceEquals(option,item);SelectedItem=item;}
    [RelayCommand] async Task ConfirmAsync()
    {
        if(ActiveEdge is null||SelectedItem is null||IsBusy)return;IsBusy=true;ErrorMessage=null;
        try
        {
            var side=ActiveEdge.Value;var result=SelectedItem.Id.HasValue?await edgeBands.SetEdgeBandAsync(partId,side,SelectedItem.Id.Value):await edgeBands.RemoveEdgeBandAsync(partId,side);
            if(!result.IsSuccess){if(result.ErrorCode==ApplicationErrorCode.NotFound&&await parts.GetPartAsync(partId) is null){await NotFoundAsync();return;}ErrorMessage="Kantovanje nije sačuvano.\nPokušaj ponovo.";return;}
            var loaded=(await edgeBands.GetAssignmentsAsync(partId)).FirstOrDefault(x=>x.Side==side);if(loaded is null)assignments.Remove(side);else assignments[side]=loaded;await UpdateBoardAsync();IsPickerOpen=false;ActiveEdge=null;
        }
        catch{ErrorMessage="Kantovanje nije sačuvano.\nPokušaj ponovo.";}
        finally{IsBusy=false;}
    }
    [RelayCommand] void ClosePicker(){IsPickerOpen=false;ActiveEdge=null;}
    [RelayCommand] Task CreateAsync()=>navigation.GoToNewEdgeBandAsync();
    async Task NotFoundAsync(){IsNotFound=true;IsLoading=false;ErrorMessage="Deo više ne postoji.";await navigation.ShowMessageAsync("Deo","Deo više ne postoji.");await navigation.GoBackAsync();}
}
