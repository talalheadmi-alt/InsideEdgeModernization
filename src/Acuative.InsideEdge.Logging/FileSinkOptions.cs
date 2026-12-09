namespace Acuative.InsideEdge.Logging;

public sealed class FileSinkOptions
{
    public bool Enabled { get; set; } = true;
    public string Path { get; set; } = "logs/insideedge-.log";
    public int RetainedFileCountLimit { get; set; } = 30;
    public int FileSizeLimitMegabytes { get; set; } = 50;
}
