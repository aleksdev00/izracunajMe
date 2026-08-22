namespace FurnitureCuttingAssistant.Core.Application.Validation;

public enum ValidationErrorCode
{
    ProjectNameRequired,
    ElementNameRequired,
    ElementWidthInvalid,
    ElementHeightInvalid,
    ElementDepthInvalid,
    PartNameRequired,
    PartQuantityInvalid,
    PartLengthInvalid,
    PartWidthInvalid,
    PartMaterialRequired,
    MaterialNameRequired,
    MaterialThicknessInvalid,
    EdgeBandNameRequired,
    EdgeBandThicknessInvalid,
    EdgeBandAssignmentPartRequired,
    EdgeBandAssignmentEdgeBandRequired,
    EdgeBandAssignmentSideInvalid
}
