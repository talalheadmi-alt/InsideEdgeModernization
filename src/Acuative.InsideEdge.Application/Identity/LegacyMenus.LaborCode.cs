namespace Acuative.InsideEdge.Application.Identity;

public static partial class LegacyMenus
{
    /// <summary>
    /// Menu of the legacy Labor Rates sub-form (Client Profile, Client Contract, Labor Rates). The labor rates of the
    /// Labor Codes screen check its <see cref="LaborRatesOperation"/> permission besides "Labor Codes".
    /// </summary>
    public const string LaborRatesMenu = "Client Profile";

    /// <summary>Operation (sub-form permission) of "Client Profile": the Labor Rates grid of a client contract.</summary>
    public const string LaborRatesOperation = "labor rates";
}
