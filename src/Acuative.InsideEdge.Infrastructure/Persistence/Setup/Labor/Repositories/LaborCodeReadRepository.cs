using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.Labor.Contracts;
using Acuative.InsideEdge.Domain.Setup.Labor;
using Acuative.InsideEdge.Infrastructure.Persistence.Repositories;
using Acuative.InsideEdge.Infrastructure.Persistence.Setup.Labor.Queries;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Setup.Labor.Repositories;

/// <summary>Keyed reads of dbo.labor plus the labor type, labor class and tax code descriptions and the last updater's name.</summary>
public sealed class LaborCodeReadRepository(AppDbContext context, IDapperContext dapper) : DapperReadRepository<LaborCode>(context, dapper)
{
    public override async Task<TDto?> GetByKeyAsync<TDto>(object[] keyValues, CancellationToken ct = default) where TDto : class
    {
        var dto = await base.GetByKeyAsync<TDto>(keyValues, ct);
        if (dto is LaborCodeDto row)
        {
            var queries = new LaborCodeQueries(Context);
            row.LaborTypeDesc = (await queries.GetLaborTypeNamesAsync(ct)).GetValueOrDefault(row.LaborTypeCd.Trim());
            row.LaborClassDesc = row.LaborClassCd is { } laborClass ? (await queries.GetLaborClassNamesAsync(ct)).GetValueOrDefault(laborClass.Trim()) : null;
            row.TaxCdTypeDesc = row.TaxCdType is { } taxCode ? (await queries.GetTaxCodeTypeNamesAsync(ct)).GetValueOrDefault(taxCode.Trim()) : null;
            var names = await EmployeeNames.LoadAsync(Context, [row.LastUpdateUserId], ct);
            row.LastUpdateUserName = EmployeeNames.AuditName(row.LastUpdateUserId, names);
        }

        return dto;
    }
}
