using CommunityToolkit.Mvvm.ComponentModel;
using FurnitureCuttingAssistant.Core.Domain.Entities;
using FurnitureCuttingAssistant.Core.Domain.Enums;

namespace FurnitureCuttingAssistant.Features.EdgeBanding;

public partial class EdgeBandPickerItem(EdgeBand? band,bool selected=false):ObservableObject
{
    public EdgeBand? Band=>band;
    public Guid? Id=>band?.Id;
    public string Name=>band?.Name??"Bez kanta";
    public string Metadata=>band is null?string.Empty:string.Join(" · ",new[]{EdgeBandPresentation.TypeName(band.Type),EdgeBandPresentation.Thickness(band.Thickness)});
    public bool HasMetadata=>band is not null;
    [ObservableProperty] private bool isSelected=selected;
    public string SelectionMark=>IsSelected?"●":"○";
    partial void OnIsSelectedChanged(bool value)=>OnPropertyChanged(nameof(SelectionMark));
}

public sealed record EdgeBandTypeOption(string Label,EdgeBandType Value){public override string ToString()=>Label;}
