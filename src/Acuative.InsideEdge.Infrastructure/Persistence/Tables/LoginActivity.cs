namespace Acuative.InsideEdge.Infrastructure.Persistence.Tables;

internal sealed class LoginActivity
{
    public int ActivityId { get; set; }
    public int EmployeeId { get; set; }
    public DateTime LastLoginDt { get; set; }
    public string? IpAddress { get; set; }
    public string? ChangedPw { get; set; }
    public string? ForgotPw { get; set; }
    public string? SuccessfulLogin { get; set; }
    public string? ActivityError { get; set; }
    public int LastUpdateUserId { get; set; }
    public DateTime LastUpdateDateTime { get; set; }
    public string? Comments { get; set; }
    public string? ResetPasswordByAdmin { get; set; }
}
