using Acuative.InsideEdge.Domain.Common;

namespace Acuative.InsideEdge.Domain.Setup;

public abstract class SetupEntity : IAuditableEntity, IRowVersioned
{
    public int LastUpdateUserId { get; set; }
    public DateTime LastUpdateDt { get; set; }
    public byte[] RowVersion { get; set; } = [];
}
