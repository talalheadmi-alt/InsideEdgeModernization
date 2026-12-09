namespace Acuative.InsideEdge.Infrastructure.Persistence.Repositories.Rows;

internal sealed class EmployeePasswordRow
{
#pragma warning disable IDE1006 // Names match the stored procedure columns.
    public int emp_id { get; set; }
    public string? emp_email_addr { get; set; }
    public string? web_pw { get; set; }
    public string? temp_pw { get; set; }
    public DateTime? pw_expire_dt { get; set; }
    public DateTime? temp_pw_expire_dt { get; set; }
#pragma warning restore IDE1006
}
