namespace Acuative.InsideEdge.Application.Identity.Models;

public sealed record LoginHistoryEntry(DateTime LoggedInAt, string? IpAddress);
