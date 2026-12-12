using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Domain.Setup.Geography;
using Acuative.InsideEdge.Infrastructure.Persistence.Repositories;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Setup.Geography.Repositories;

public sealed class ZoneReadRepository(AppDbContext context, IDapperContext dapper) : DapperReadRepository<Zone>(context, dapper)
{
    private const short HiddenZone = 11;

    protected override IReadOnlyList<DefaultFilter> DefaultFilters { get; } =
        [new(nameof(Zone.ZoneId), FilterOperator.NotEqual, HiddenZone)];
}
