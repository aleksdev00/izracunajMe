using FurnitureCuttingAssistant.Core.Application.Calculations;
using FurnitureCuttingAssistant.Core.Domain.Enums;

namespace FurnitureCuttingAssistant.Core.Domain.Geometry;

/// <summary>
/// Canonical workshop geometry: Top/Bottom span Part.Length; Left/Right span Part.Width.
/// Current persisted Part dimensions are legacy/current workshop dimensions. Their semantic
/// classification as finished or cut dimensions has not yet been migrated.
/// </summary>
public static class PartEdgeGeometry
{
    public static PartDimensionAxis AxisFor(EdgeSide side) => side switch
    {
        EdgeSide.Top or EdgeSide.Bottom => PartDimensionAxis.Length,
        EdgeSide.Left or EdgeSide.Right => PartDimensionAxis.Width,
        _ => throw new ArgumentOutOfRangeException(nameof(side), side, null)
    };

    public static decimal SideLength(decimal length, decimal width, EdgeSide side) =>
        AxisFor(side) == PartDimensionAxis.Length ? length : width;
}
