using CommunityToolkit.Mvvm.ComponentModel;
using FurnitureCuttingAssistant.Core.Domain.Entities;
using FurnitureCuttingAssistant.Core.Domain.Enums;

namespace FurnitureCuttingAssistant.Features.Materials;

public partial class MaterialCardModel(Material material, bool isAssigned = false) : ObservableObject
{
    public Guid Id { get; } = material.Id;
    public string Name { get; } = material.Name;
    public string Code { get; } = material.Code ?? string.Empty;
    public MaterialType Type { get; } = material.Type;
    public string Metadata { get; } = string.Join(" · ", new[] { material.Code, MaterialPresentation.TypeName(material.Type), MaterialPresentation.Thickness(material.Thickness) }.Where(x => !string.IsNullOrWhiteSpace(x)));
    [ObservableProperty] private bool isAssigned = isAssigned;
    public string AssignmentText => IsAssigned ? "Dodato" : string.Empty;
    partial void OnIsAssignedChanged(bool value) => OnPropertyChanged(nameof(AssignmentText));
}

public sealed record MaterialFilterOption(string Label, MaterialType? Type)
{
    public override string ToString() => Label;
}

public sealed record MaterialTypeOption(string Label, MaterialType Value)
{
    public override string ToString() => Label;
}
