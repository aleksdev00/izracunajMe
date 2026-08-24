using FurnitureCuttingAssistant.Core.Application.Models;

namespace FurnitureCuttingAssistant.Core.Application.Services;

public interface IDocumentProfileService
{
    DocumentProfile Get();
    void Save(DocumentProfile profile);
}

