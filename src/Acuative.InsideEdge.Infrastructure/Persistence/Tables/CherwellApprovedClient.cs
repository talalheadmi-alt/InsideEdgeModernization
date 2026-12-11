namespace Acuative.InsideEdge.Infrastructure.Persistence.Tables;

/// <summary>dbo.chw_approved_clients (legacy table, all columns; api_key not mapped (sensitive)).</summary>
internal sealed class CherwellApprovedClient
{
    public int RecordId { get; set; }
    public string ClientUserId { get; set; } = null!;
    public int ClientId { get; set; }
    public string? ContractCode { get; set; }
    public string? ClientName { get; set; }
    public string? CaLandscapeId { get; set; }
    public string? CaLandscapeName { get; set; }
    public bool CaDeviceSync { get; set; }
    public bool CaModuleSync { get; set; } = true;
    public bool CaSiteHealthSync { get; set; }
    public string LocationPrefix { get; set; } = null!;
    public string ActiveIndicator { get; set; } = null!;
    public int LastUpdateUserId { get; set; }
    public DateTime LastUpdateDateTime { get; set; }
    public byte[] RowVersion { get; set; } = null!;
    public string? FismaSyncGroup { get; set; }
    public bool ChwSync { get; set; } = true;
    public DateTime CreatedDateTime { get; set; }
    public int? CaLocationLevel { get; set; }
    public bool NoiEnabledDefault { get; set; } = true;
    public string? PrimaryLogoUrl { get; set; }
    public string? SecondaryLogoUrl { get; set; }
    public bool ShowInClientPortal { get; set; } = true;
    public bool CanSubmitServiceRequests { get; set; }
    public bool ShowAcuativeLogo { get; set; } = true;
    public bool ShowInCircuitsPortal { get; set; }
    public bool SitesByClient { get; set; }
    public string? Notes { get; set; }
    public string SiteLabel { get; set; } = null!;
    public bool ChangeApprovalRequired { get; set; }
    public bool CircuitSync { get; set; }
    public bool FismaSync { get; set; }
    public bool ShowBillingData { get; set; }
    public string? FilesharePath { get; set; }
    public bool? FileUploadsEnabled { get; set; }
    public string? ChangeOwner { get; set; }
}
