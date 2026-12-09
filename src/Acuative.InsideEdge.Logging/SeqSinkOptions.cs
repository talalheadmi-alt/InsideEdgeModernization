namespace Acuative.InsideEdge.Logging;

public sealed class SeqSinkOptions
{
    public bool Enabled { get; set; }
    public string ServerUrl { get; set; } = "http://localhost:5341";
    public string? ApiKey { get; set; }
}
