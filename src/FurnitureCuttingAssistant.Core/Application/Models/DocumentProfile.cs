namespace FurnitureCuttingAssistant.Core.Application.Models;

public enum PdfMeasurementUnit
{
    Centimetres,
    Millimetres
}

public sealed record DocumentProfile(string DocumentDisplayName, PdfMeasurementUnit PdfMeasurementUnit);

