namespace Acuative.InsideEdge.Infrastructure.Persistence.Tables;

internal sealed class RoleEmployee
{
    public short RoleId { get; set; }
    public int EmployeeId { get; set; }
    public int LastUpdateUserId { get; set; }
    public DateTime LastUpdateDateTime { get; set; }
}
