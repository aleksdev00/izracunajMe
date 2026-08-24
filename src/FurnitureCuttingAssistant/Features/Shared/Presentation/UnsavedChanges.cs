namespace FurnitureCuttingAssistant.Features.Shared.Presentation;

public interface IUnsavedChanges
{
    bool HasUnsavedChanges { get; }
    bool IsCriticalOperationInProgress { get; }
}

public sealed class DirtyStateTracker
{
    private string baseline = string.Empty;
    public void Accept(string fingerprint) => baseline = fingerprint ?? string.Empty;
    public bool IsDirty(string fingerprint) => !string.Equals(baseline, fingerprint ?? string.Empty, StringComparison.Ordinal);
}
