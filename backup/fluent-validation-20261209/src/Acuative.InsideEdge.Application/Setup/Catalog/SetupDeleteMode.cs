namespace Acuative.InsideEdge.Application.Setup.Catalog;

/// <summary>How DELETE behaves for a setup table.</summary>
public enum SetupDeleteMode
{
    /// <summary>The table has no DELETE endpoint.</summary>
    None,

    /// <summary>DELETE sets active_ind to 'N'; the row can be reactivated with PUT.</summary>
    Soft,

    /// <summary>DELETE removes the row (cc_rpt_* tables).</summary>
    Hard
}
