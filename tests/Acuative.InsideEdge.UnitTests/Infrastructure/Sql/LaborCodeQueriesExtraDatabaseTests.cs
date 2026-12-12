using Acuative.InsideEdge.Application.Setup.Labor.Contracts;
using Acuative.InsideEdge.Infrastructure.Persistence.Setup.Labor.Queries;
using Acuative.InsideEdge.Infrastructure.Persistence.Setup.Labor.Repositories;

namespace Acuative.InsideEdge.UnitTests.Infrastructure.Sql;

/// <summary>
/// The tax code reads of the Labor Codes screen with the paths <see cref="LaborCodeQueriesDatabaseTests"/> does not try:
/// the labor code row (LaborCodeReadRepository) that resolves its tax code type name, for every stored tax code type,
/// none, and a key that does not exist, and lookups of the type names in other case or padded.
/// </summary>
[Collection(LocalDatabaseCollection.Name)]
public sealed class LaborCodeQueriesExtraDatabaseTests
{
    [LocalDatabaseFact]
    public async Task Labor_code_tax_reads_return_the_recorded_rows()
    {
        await using var db = await LocalDatabase.OpenAsync();
        var queries = new LaborCodeQueries(db.Context);
        var repository = new LaborCodeReadRepository(db.Context, db.Dapper);
        var snapshot = new ResultSnapshot("LaborCodeQueriesExtra");

        var perTaxType = await db.QueryAsync<string>(
            "SELECT RTRIM(MIN([labor_cd])) FROM [dbo].[labor] GROUP BY [tax_cd_type] " +
            "UNION SELECT RTRIM(MAX([labor_cd])) FROM [dbo].[labor] GROUP BY [tax_cd_type] ORDER BY 1;");
        var taxTypes = await db.QueryAsync<string>("SELECT RTRIM([tax_cd_type]) FROM [dbo].[tax_code_type] ORDER BY 1;");
        Assert.NotEmpty(perTaxType);
        Assert.NotEmpty(taxTypes);

        foreach (var code in perTaxType.Append("NO SUCH"))
        {
            snapshot.Add($"row {code}", await repository.GetByKeyAsync<LaborCodeDto>([code]));
        }

        var names = await queries.GetTaxCodeTypeNamesAsync();
        snapshot.Add("tax code type names, ordered", names.OrderBy(pair => pair.Key, StringComparer.Ordinal).ToList());
        foreach (var type in taxTypes.Append("NO SUCH"))
        {
            snapshot.Add($"tax code type {type} lower", names.GetValueOrDefault(type.ToLowerInvariant()));
            snapshot.Add($"tax code type {type} padded", names.GetValueOrDefault(type + " "));
        }

        var taxCodes = await queries.GetActiveTaxCodesAsync();
        snapshot.Add("tax codes count", taxCodes.Count);
        snapshot.Add("tax codes without a type description", taxCodes.Where(t => t.TaxCdTypeDesc is null).ToList());

        snapshot.Verify();
    }
}
