namespace DCFormaCalc.Domain.Common;

/// <summary>
/// Represents a domain invariant or business rule violation.
/// </summary>
public sealed class DomainException(string message) : Exception(message);
