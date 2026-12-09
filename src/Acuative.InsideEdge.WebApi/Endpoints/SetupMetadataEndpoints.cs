using Acuative.InsideEdge.Application.Setup.Lookups;
using Acuative.InsideEdge.Application.Setup.Metadata;
using Acuative.InsideEdge.WebApi.Http;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Acuative.InsideEdge.WebApi.Endpoints;

internal sealed class SetupMetadataEndpoints : IEndpointGroup
{
    public void Map(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/setup")
            .WithTags("Setup metadata")
            .RequireAuthorization()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("tables/{**route}", GetSchemaAsync)
            .WithName("GetSetupTableSchema")
            .WithSummary("Fields of a setup table and the actions the signed-in user may take (route as in /api/{route}).")
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapGet("lookups/{**route}", GetLookupsAsync)
            .WithName("GetSetupLookups")
            .WithSummary("Dropdown options (value, label) of a lookup table: active rows matching `search`, or the row with `value` even if inactive.")
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);
    }

    private static async Task<Results<Ok<SetupTableSchema>, ProblemHttpResult>> GetSchemaAsync(
        string route, ISetupMetadataService service, CancellationToken ct) =>
        (await service.GetSchemaAsync(route, ct)).ToOk();

    private static async Task<Results<Ok<IReadOnlyList<LookupItem>>, ProblemHttpResult>> GetLookupsAsync(
        string route, string? search, string? value, int? take, ISetupLookupService service, CancellationToken ct) =>
        (await service.GetAsync(route, search, value, take, ct)).ToOk();
}
