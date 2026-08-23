using CommunityToolkit.Mvvm.ComponentModel;
using FurnitureCuttingAssistant.Core.Domain.Entities;
using FurnitureCuttingAssistant.Core.Domain.Enums;
using FurnitureCuttingAssistant.Features.EdgeBanding;

namespace FurnitureCuttingAssistant.Features.Parts;

public partial class PartEdgeSelection:ObservableObject
{
    public PartEdgeSelection(EdgeSide side){Side=side;}
    public EdgeSide Side{get;}
    public string SideName=>EdgeBandPresentation.SideName(Side);
    [ObservableProperty] private EdgeBand? band;
    public string BandName=>Band?.Name??"Bez kanta";
    public string BandMetadata=>Band is null?string.Empty:string.Join(" · ",new[]{EdgeBandPresentation.TypeName(Band.Type),EdgeBandPresentation.Thickness(Band.Thickness)});
    public bool HasBand=>Band is not null;
    partial void OnBandChanged(EdgeBand? value){OnPropertyChanged(nameof(BandName));OnPropertyChanged(nameof(BandMetadata));OnPropertyChanged(nameof(HasBand));}
}
