namespace Acuative.InsideEdge.Application.Utilities.Contracts;

/// <summary>A code and its description (dropdown item).</summary>
public sealed record UtilityCodeOption(string Code, string Description);

/// <summary>The text the legacy screen showed after an action.</summary>
public sealed record UtilityMessageDto(string Message);
