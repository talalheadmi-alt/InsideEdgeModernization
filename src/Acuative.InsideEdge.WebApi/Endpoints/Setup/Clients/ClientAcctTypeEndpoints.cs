using Acuative.InsideEdge.Application.Identity;
using Acuative.InsideEdge.Application.Setup.Clients.Contracts;
using Acuative.InsideEdge.Application.Setup.Clients.Services;
using Acuative.InsideEdge.Domain.Identity;
using Acuative.InsideEdge.SharedKernel.Paging;
using Acuative.InsideEdge.WebApi.Authorization;
using Acuative.InsideEdge.WebApi.Http;
using Acuative.InsideEdge.WebApi.Models;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Acuative.InsideEdge.WebApi.Endpoints.Setup.Clients;

internal sealed class ClientAcctTypeEndpoints : IEndpointGroup
{
    private const string GetName = "GetClientAcctType";

    public void Map(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/client-account-types")
            .WithTags("Client Account Types")
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("", GetListAsync)
            .WithName("GetClientAcctTypeList")
            .WithSummary("List Client Account Types (paged; search, sort and filter by field).")
            .RequirePermission(LegacyMenus.ClientAcctType, PermissionLevel.View)
            .ProducesValidationProblem();

        group.MapGet("{acctTypeCd}", GetAsync)
            .WithName(GetName)
            .WithSummary("Get one Client Account Types record.")
            .RequirePermission(LegacyMenus.ClientAcctType, PermissionLevel.View)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("", CreateAsync)
            .WithName("CreateClientAcctType")
            .WithSummary("Create a Client Account Types record.")
            .RequirePermission(LegacyMenus.ClientAcctType, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPut("{acctTypeCd}", UpdateAsync)
            .WithName("UpdateClientAcctType")
            .WithSummary("Update a Client Account Types record. Send the rowVersion you read; keys cannot change.")
            .RequirePermission(LegacyMenus.ClientAcctType, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
    }

    private static async Task<Results<Ok<PagedResult<ClientAcctTypeDto>>, ProblemHttpResult>> GetListAsync(
        [AsParameters] ListQuery query, HttpRequest httpRequest, IClientAcctTypeService service, CancellationToken ct) =>
        (await service.GetPageAsync(query.ToPageRequest(httpRequest.Query), ct)).ToOk();

    private static async Task<Results<Ok<ClientAcctTypeDto>, ProblemHttpResult>> GetAsync(
        string acctTypeCd, IClientAcctTypeService service, CancellationToken ct) =>
        (await service.GetAsync([acctTypeCd], ct)).ToOk();

    private static async Task<Results<CreatedAtRoute<ClientAcctTypeDto>, ProblemHttpResult>> CreateAsync(
        CreateClientAcctTypeRequest request, IClientAcctTypeService service, CancellationToken ct) =>
        (await service.CreateAsync(request, ct)).ToCreated(GetName, dto => new { acctTypeCd = dto.AcctTypeCd });

    private static async Task<Results<Ok<ClientAcctTypeDto>, ProblemHttpResult>> UpdateAsync(
        string acctTypeCd, UpdateClientAcctTypeRequest request, IClientAcctTypeService service, CancellationToken ct) =>
        (await service.UpdateAsync([acctTypeCd], request, ct)).ToOk();
}
