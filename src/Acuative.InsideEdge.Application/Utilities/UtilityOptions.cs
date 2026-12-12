namespace Acuative.InsideEdge.Application.Utilities;

/// <summary>Settings of the Utilities screens (section "Utilities").</summary>
public sealed class UtilityOptions
{
    public const string SectionName = "Utilities";

    /// <summary>Legacy appSetting CalculateCommissionYear: Run refuses period years below it (message 4522). 0 turns it off.</summary>
    public int SalesCommissionMinimumYear { get; set; } = 2013;
}
