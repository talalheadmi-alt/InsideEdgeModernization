namespace Acuative.InsideEdge.Infrastructure.BusinessData;

public sealed class BusinessDataOptions
{
    public const string SectionName = "BusinessData";

    /// <summary>The business data XML file; relative paths are under the content root.</summary>
    public string FilePath { get; set; } = Path.Combine("App_Data", "BusinessData.xml");
}
