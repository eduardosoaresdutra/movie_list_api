using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Microsoft.AspNetCore.Http.HttpResults;
using MovieList.Application.Groups;

namespace MovieList.Api;

public record CreateGroupRequest([Required, StringLength(60)] string Name);

public record InviteRequest([Required, StringLength(40)] string Username);

public static class GroupEndpoints
{
    public static void MapGroupEndpoints(this IEndpointRouteBuilder app)
    {
        var groups = app.MapGroup("/api/groups").WithTags("Groups").RequireAuthorization();
        groups.MapGet("/", List).WithSummary("List the groups you are in");
        groups.MapPost("/", Create).WithSummary("Create a group");
        groups.MapGet("/{groupId:int}", Get).WithSummary("Get a group, its members and its open invitations");
        groups.MapPost("/{groupId:int}/invitations", Invite).WithSummary("Invite someone by username");

        var invitations = app.MapGroup("/api/invitations").WithTags("Invitations").RequireAuthorization();
        invitations.MapGet("/", ListInvitations).WithSummary("List your open invitations");
        invitations.MapPost("/{groupId:int}/accept", Accept).WithSummary("Accept an invitation and join the group");
        invitations.MapDelete("/{groupId:int}", Decline).WithSummary("Decline an invitation");
    }

    private static async Task<Ok<IReadOnlyList<GroupSummary>>> List(
        ClaimsPrincipal user, IGroupService groups, CancellationToken ct) =>
        TypedResults.Ok(await groups.ListAsync(user.UserId(), ct));

    private static async Task<Results<Created<GroupSummary>, ProblemHttpResult>> Create(
        CreateGroupRequest request, ClaimsPrincipal user, IGroupService groups, CancellationToken ct)
    {
        var result = await groups.CreateAsync(user.UserId(), request.Name, ct);
        return result.Error is { } error
            ? error.ToProblem()
            : TypedResults.Created($"/api/groups/{result.Value.Id}", result.Value);
    }

    private static async Task<Results<Ok<GroupDetails>, ProblemHttpResult>> Get(
        int groupId, ClaimsPrincipal user, IGroupService groups, CancellationToken ct)
    {
        var result = await groups.GetAsync(user.UserId(), groupId, ct);
        return result.Error is { } error ? error.ToProblem() : TypedResults.Ok(result.Value);
    }

    private static async Task<Results<NoContent, ProblemHttpResult>> Invite(
        int groupId, InviteRequest request, ClaimsPrincipal user, IGroupService groups, CancellationToken ct) =>
        (await groups.InviteAsync(user.UserId(), groupId, request.Username, ct)).ToNoContent();

    private static async Task<Ok<IReadOnlyList<InvitationDetails>>> ListInvitations(
        ClaimsPrincipal user, IGroupService groups, CancellationToken ct) =>
        TypedResults.Ok(await groups.ListInvitationsAsync(user.UserId(), ct));

    private static async Task<Results<NoContent, ProblemHttpResult>> Accept(
        int groupId, ClaimsPrincipal user, IGroupService groups, CancellationToken ct) =>
        (await groups.AcceptInvitationAsync(user.UserId(), groupId, ct)).ToNoContent();

    private static async Task<Results<NoContent, ProblemHttpResult>> Decline(
        int groupId, ClaimsPrincipal user, IGroupService groups, CancellationToken ct) =>
        (await groups.DeclineInvitationAsync(user.UserId(), groupId, ct)).ToNoContent();
}
