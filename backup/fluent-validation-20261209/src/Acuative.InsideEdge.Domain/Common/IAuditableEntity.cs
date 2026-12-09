namespace Acuative.InsideEdge.Domain.Common;

public interface IAuditableEntity
{
    int LastUpdateUserId { get; set; }
    DateTime LastUpdateDt { get; set; }
}
