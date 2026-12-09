namespace Acuative.InsideEdge.Infrastructure.Persistence.Legacy;

internal sealed class LegacyLoginActivity
{
    public int ActivityId { get; set; }
    public int EmployeeId { get; set; }
    public DateTime LastLoginDt { get; set; }
    public string? IpAddress { get; set; }
    public string? ChangedPw { get; set; }
    public string? ForgotPw { get; set; }
    public string? SuccessfulLogin { get; set; }
    public string? ActivityError { get; set; }
}
