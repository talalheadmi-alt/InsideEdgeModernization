using Serilog.Events;

namespace Acuative.InsideEdge.Logging;

public sealed class DatabaseSinkOptions
{
    public bool Enabled { get; set; }
    public string ConnectionStringName { get; set; } = "DefaultConnection";
    public string Schema { get; set; } = "log";
    public string Table { get; set; } = "app_log";
    public LogEventLevel MinimumLevel { get; set; } = LogEventLevel.Warning;
}
