using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Domain.Setup.Clients;
using Acuative.InsideEdge.Infrastructure.Persistence.Repositories;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Setup.Clients.Repositories;

/// <summary>Billing periods in the legacy order (SQL_ALL_PERIOD: ORDER BY period_yr, period_mo); the key is (period_mo, period_yr).</summary>
public sealed class PeriodReadRepository(AppDbContext context, IDapperContext dapper) : DapperReadRepository<Period>(context, dapper)
{
    protected override IReadOnlyList<string> DefaultOrder { get; } = [nameof(Period.PeriodYr), nameof(Period.PeriodMo)];
}
