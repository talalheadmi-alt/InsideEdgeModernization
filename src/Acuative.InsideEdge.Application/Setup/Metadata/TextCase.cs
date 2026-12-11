namespace Acuative.InsideEdge.Application.Setup.Metadata;

/// <summary>How the text typed into a column of a legacy grid screen is stored.</summary>
public enum TextCase
{
    /// <summary>As typed.</summary>
    Keep,

    /// <summary>Upper case (the legacy default for grid text cells).</summary>
    Upper,

    /// <summary>Lower case (e-mail addresses and ship via).</summary>
    Lower
}
