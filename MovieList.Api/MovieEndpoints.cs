using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Microsoft.AspNetCore.Http.HttpResults;
using MovieList.Application.Movies;

namespace MovieList.Api;

public record AddMovieRequest([Required, StringLength(200)] string Title);

public record UpdateMovieRequest(bool Watched);

public static class MovieEndpoints
{
    // One list shared by everyone who is signed in.
    public static void MapMovieEndpoints(this IEndpointRouteBuilder app)
    {
        var movies = app.MapGroup("/api/movies").WithTags("Movies").RequireAuthorization();

        movies.MapGet("/", List).WithSummary("List the movies");
        movies.MapPost("/", Add).WithSummary("Add a movie");
        movies.MapPatch("/{id:int}", Update).WithSummary("Mark a movie as watched or not watched");
        movies.MapDelete("/{id:int}", Remove).WithSummary("Remove a movie");
    }

    private static async Task<Ok<IReadOnlyList<MovieDetails>>> List(IMovieService movies, CancellationToken ct) =>
        TypedResults.Ok(await movies.ListAsync(ct));

    private static async Task<Results<Created<MovieDetails>, ProblemHttpResult>> Add(
        AddMovieRequest request, ClaimsPrincipal principal, IMovieService movies, CancellationToken ct)
    {
        var result = await movies.AddAsync(principal.UserId(), request.Title, ct);
        return result.Error is { } error
            ? error.ToProblem()
            : TypedResults.Created($"/api/movies/{result.Value.Id}", result.Value);
    }

    private static async Task<Results<NoContent, ProblemHttpResult>> Update(
        int id, UpdateMovieRequest request, IMovieService movies, CancellationToken ct)
    {
        var result = await movies.SetWatchedAsync(id, request.Watched, ct);
        return result.Error is { } error ? error.ToProblem() : TypedResults.NoContent();
    }

    private static async Task<Results<NoContent, ProblemHttpResult>> Remove(
        int id, IMovieService movies, CancellationToken ct)
    {
        var result = await movies.RemoveAsync(id, ct);
        return result.Error is { } error ? error.ToProblem() : TypedResults.NoContent();
    }
}
