namespace Acuative.InsideEdge.Logging;

public sealed class LogSinkOptions
{
    public const string SectionName = "LogSinks";

    public FileSinkOptions File { get; set; } = new();
    public ConsoleSinkOptions Console { get; set; } = new();
    public DatabaseSinkOptions Database { get; set; } = new();
    public SeqSinkOptions Seq { get; set; } = new();
}
