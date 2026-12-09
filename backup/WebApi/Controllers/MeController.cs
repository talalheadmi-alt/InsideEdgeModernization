using InsideEdge.Application.Identity;
using InsideEdge.Application.Identity.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace InsideEdge.WebApi.Controllers;

[Route("api/me")]
[Tags("Authentication")]
public sealed class MeController(IAuthService authService) : ApiControllerBase
{
    [HttpGet]
    [Authorize]
    [EndpointSummary("The signed-in user with the menu tree and the operation permissions.")]
    [ProducesResponseType<CurrentUserResponse>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, ProblemJson)]
    public async Task<IActionResult> Get(CancellationToken ct) =>
        ToActionResult(await authService.GetCurrentUserAsync(ct));
}
