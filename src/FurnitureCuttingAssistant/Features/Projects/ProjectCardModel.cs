namespace FurnitureCuttingAssistant.Features.Projects;

public sealed record ProjectCardModel(Guid Id, string Name, string ElementCountText, string LastModifiedText, bool IsArchived = false);
