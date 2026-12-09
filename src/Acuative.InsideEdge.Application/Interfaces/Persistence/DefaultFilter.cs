namespace Acuative.InsideEdge.Application.Interfaces.Persistence;

public sealed record DefaultFilter(string PropertyName, FilterOperator Operator, object Value);
