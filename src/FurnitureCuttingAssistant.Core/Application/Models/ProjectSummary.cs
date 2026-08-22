using FurnitureCuttingAssistant.Core.Domain.Entities;

namespace FurnitureCuttingAssistant.Core.Application.Models;

public sealed record ProjectSummary(Project Project, int ElementCount);
