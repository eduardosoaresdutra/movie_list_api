using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using MovieList.Application;
using MovieList.Application.Movies;
using MovieList.Domain;

namespace MovieList.Api;

// Properties and not constructor parameters, because form binding refuses a form that leaves out a parameter.
public class AddMovieForm
{
    [Required, StringLength(200)] public string Title { get; init; } = "";
    [StringLength(2000)] public string? Description { get; init; }
    [Required, EnumDataType(typeof(Genre))] public Genre? Genre { get; init; }
    public IFormFile? Image { get; init; }
}

public record UpdateMovieRequest(bool Watched);

public record VoteRequest([Range(Movie.LowestVote, Movie.HighestVote)] int Score);

public static class MovieEndpoints
{
    public static void MapMovieEndpoints(this IEndpointRouteBuilder app)
    {
        var movies = app.MapGroup("/api/groups/{groupId:int}/movies").WithTags("Movies").RequireAuthorization();

        movies.MapGet("/", List).WithSummary("List a group's movies, most wanted first");
        movies.MapPost("/", Add).WithSummary("Add a movie")
            // The session cookie is SameSite=Strict, so other sites cannot send this form for a user.
            .DisableAntiforgery()
            // A little more than the image limit, to leave room for the other fields.
            .WithMetadata(new RequestSizeLimitAttribute(ImageFile.MaxBytes + 1024 * 1024));
        movies.MapGet("/{movieId:int}/image", GetImage).WithSummary("Get a movie's image");
        movies.MapPut("/{movieId:int}/vote", Vote).WithSummary("Vote from 0 to 5 on how much you want to watch it");
        movies.MapPatch("/{movieId:int}", Update).WithSummary("Mark a movie as watched or not watched");
        movies.MapDelete("/{movieId:int}", Remove).WithSummary("Remove a movie");
    }

    private static async Task<Results<Ok<IReadOnlyList<MovieDetails>>, ProblemHttpResult>> List(
        int groupId, ClaimsPrincipal user, IMovieService movies, CancellationToken ct)
    {
        var result = await movies.ListAsync(user.UserId(), groupId, ct);
        return result.Error is { } error ? error.ToProblem() : TypedResults.Ok(result.Value);
    }

    private static async Task<Results<Created<MovieDetails>, ProblemHttpResult>> Add(
        int groupId, [FromForm] AddMovieForm form, ClaimsPrincipal user, IMovieService movies, CancellationToken ct)
    {
        var movie = new NewMovie(form.Title, form.Description, form.Genre!.Value, await ReadAsync(form.Image, ct));
        var result = await movies.AddAsync(user.UserId(), groupId, movie, ct);
        return result.Error is { } error
            ? error.ToProblem()
            : TypedResults.Created($"/api/groups/{groupId}/movies/{result.Value.Id}", result.Value);
    }

    private static async Task<Results<FileContentHttpResult, ProblemHttpResult>> GetImage(
        int groupId, int movieId, ClaimsPrincipal user, IMovieService movies, HttpResponse response, CancellationToken ct)
    {
        var result = await movies.GetImageAsync(user.UserId(), groupId, movieId, ct);
        if (result.Error is { } error) return error.ToProblem();

        response.Headers.XContentTypeOptions = "nosniff";
        // An image never changes once its movie is added. Only this user's browser may keep it.
        response.Headers.CacheControl = "private, max-age=86400";
        return TypedResults.File(result.Value.Content, result.Value.ContentType);
    }

    private static async Task<Results<NoContent, ProblemHttpResult>> Vote(
        int groupId, int movieId, VoteRequest request, ClaimsPrincipal user, IMovieService movies, CancellationToken ct) =>
        (await movies.VoteAsync(user.UserId(), groupId, movieId, request.Score, ct)).ToNoContent();

    private static async Task<Results<NoContent, ProblemHttpResult>> Update(
        int groupId, int movieId, UpdateMovieRequest request, ClaimsPrincipal user, IMovieService movies, CancellationToken ct) =>
        (await movies.SetWatchedAsync(user.UserId(), groupId, movieId, request.Watched, ct)).ToNoContent();

    private static async Task<Results<NoContent, ProblemHttpResult>> Remove(
        int groupId, int movieId, ClaimsPrincipal user, IMovieService movies, CancellationToken ct) =>
        (await movies.RemoveAsync(user.UserId(), groupId, movieId, ct)).ToNoContent();

    private static async Task<byte[]?> ReadAsync(IFormFile? file, CancellationToken ct)
    {
        // A browser sends an empty file when the image field is left blank.
        if (file is null or { Length: 0 }) return null;
        using var buffer = new MemoryStream((int)file.Length);
        await file.CopyToAsync(buffer, ct);
        return buffer.ToArray();
    }
}
