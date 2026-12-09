namespace Acuative.InsideEdge.SharedKernel.Primitives;

public interface IDomainEvent
{
    DateTime OccurredOn { get; }
}
