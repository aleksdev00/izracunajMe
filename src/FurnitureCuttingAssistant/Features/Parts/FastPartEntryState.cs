namespace FurnitureCuttingAssistant.Features.Parts;

public sealed record FastPartEntryState(
    Guid MaterialId,
    string Name,
    string QuantityText,
    string LengthText,
    string WidthText,
    string Note)
{
    public static FastPartEntryState Next(Guid preservedMaterialId) =>
        new(preservedMaterialId,string.Empty,"1",string.Empty,string.Empty,string.Empty);
}

public static class PartQuantityAdjustment
{
    public static string Increment(string? value)
    {
        if(!int.TryParse(value?.Trim(),out var quantity)||quantity<1)quantity=1;
        return quantity<int.MaxValue?(quantity+1).ToString():quantity.ToString();
    }

    public static string Decrement(string? value)
    {
        if(!int.TryParse(value?.Trim(),out var quantity)||quantity<=1)return "1";
        return (quantity-1).ToString();
    }
}
