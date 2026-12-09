using Acuative.InsideEdge.Domain.Common;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Legacy;

/// <summary>dbo.emp_phone_num: one phone number of an employee. Only the number and extension are updated by the portal.</summary>
internal sealed class LegacyEmployeePhone : IAuditableEntity
{
    public int PhoneId { get; set; }
    public int EmployeeId { get; set; }
    public string Number { get; set; } = string.Empty;
    public string? TypeCode { get; set; }
    public string? Extension { get; set; }
    public int? CarrierId { get; set; }
    public byte? Priority { get; set; }
    public int LastUpdateUserId { get; set; }
    public DateTime LastUpdateDt { get; set; }
    public byte[] RowVersion { get; set; } = [];
}
