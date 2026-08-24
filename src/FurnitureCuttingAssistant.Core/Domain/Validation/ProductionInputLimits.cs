namespace FurnitureCuttingAssistant.Core.Domain.Validation;

/// <summary>Technical safety ceilings, intentionally far beyond normal workshop values.</summary>
public static class ProductionInputLimits
{
    public const int NameLength = 200;
    public const int CodeLength = 100;
    public const int NoteLength = 10_000;
    public const int DocumentDisplayNameLength = 120;
    public const int Quantity = 1_000_000;
    public const decimal DimensionMillimetres = 1_000_000m;
    public const decimal ThicknessMillimetres = 10_000m;
}
