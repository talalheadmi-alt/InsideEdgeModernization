namespace Acuative.InsideEdge.Application.Interfaces.Integrations;

public sealed record AddressVerificationResult(
    AddressVerificationLevel Level,
    IReadOnlyList<string> FormattedLines,
    IReadOnlyList<string> Suggestions);
