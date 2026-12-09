namespace Acuative.InsideEdge.Domain.Common;

public interface IRowVersioned
{
    byte[] RowVersion { get; set; }
}
