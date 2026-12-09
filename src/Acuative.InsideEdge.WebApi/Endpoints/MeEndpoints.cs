using Acuative.InsideEdge.Application.Identity;
using Acuative.InsideEdge.Application.Identity.Menus;
using Acuative.InsideEdge.Application.Identity.Models;
using Acuative.InsideEdge.Application.Identity.Profile;
using Acuative.InsideEdge.WebApi.Http;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Acuative.InsideEdge.WebApi.Endpoints;

internal sealed class MeEndpoints : IEndpointGroup
{
    public void Map(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/me")
            .WithTags("Authentication");

        group.MapGet("", GetAsync)
            .WithName("GetCurrentUser")
            .WithSummary("The signed-in user with the menu tree and the operation permissions.")
            .RequireAuthorization()
            .ProducesProblem(StatusCodes.Status401Unauthorized);

        group.MapGet("menu", GetMenuAsync)
            .WithName("GetCurrentUserMenu")
            .WithSummary("The legacy menu tree the signed-in user may see (permitted items and the folders above them), with setup tables marked.")
            .RequireAuthorization()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("profile", GetProfileAsync)
            .WithName("GetCurrentUserProfile")
            .WithSummary("The signed-in employee's details: name, title, department, address and phone numbers.")
            .RequireAuthorization()
            .ProducesProblem(StatusCodes.Status401Unauthorized);

        group.MapPut("profile", UpdateProfileAsync)
            .WithName("UpdateCurrentUserProfile")
            .WithSummary("Change the numbers of the signed-in employee's own phone rows. Send each phone's rowVersion.")
            .RequireAuthorization()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
    }

    private static async Task<Results<Ok<ProfileResponse>, ProblemHttpResult>> GetProfileAsync(
        IProfileService profileService, CancellationToken ct) =>
        (await profileService.GetAsync(ct)).ToOk();

    private static async Task<Results<Ok<ProfileResponse>, ProblemHttpResult>> UpdateProfileAsync(
        UpdateProfileRequest request, IProfileService profileService, CancellationToken ct) =>
        (await profileService.UpdatePhonesAsync(request, ct)).ToOk();

    private static async Task<Results<Ok<CurrentUserResponse>, ProblemHttpResult>> GetAsync(
        IAuthService authService, CancellationToken ct) =>
        (await authService.GetCurrentUserAsync(ct)).ToOk();

    private static async Task<Results<Ok<MenuTreeResponse>, ProblemHttpResult>> GetMenuAsync(
        IMenuService menuService, CancellationToken ct) =>
        (await menuService.GetMenuAsync(ct)).ToOk();
}
