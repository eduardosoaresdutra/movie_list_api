using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.JsonWebTokens;
using MovieList.Api.Data;

namespace MovieList.Api.Movies;

public record AddMovieRequest([Required, StringLength(200)] string Title);

public record UpdateMovieRequest(bool Watched);

public record MovieResponse(int Id, string Title, bool Watched, string AddedBy, DateTimeOffset CreatedAt);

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

    private static async Task<Ok<List<MovieResponse>>> List(AppDbContext db, CancellationToken ct) =>
        TypedResults.Ok(await db.Movies
            .OrderBy(m => m.Watched).ThenByDescending(m => m.Id)
            .Select(m => new MovieResponse(m.Id, m.Title, m.Watched, m.AddedBy.Username, m.CreatedAt))
            .ToListAsync(ct));

    private static async Task<Results<Created<MovieResponse>, UnauthorizedHttpResult>> Add(
        AddMovieRequest request, ClaimsPrincipal principal, AppDbContext db, CancellationToken ct)
    {
        var userId = int.Parse(principal.FindFirstValue(JwtRegisteredClaimNames.Sub)!);
        var user = await db.Users.FindAsync([userId], ct);
        if (user is null) return TypedResults.Unauthorized();

        var movie = new Movie { Title = request.Title.Trim(), AddedBy = user };
        db.Movies.Add(movie);
        await db.SaveChangesAsync(ct);

        return TypedResults.Created($"/api/movies/{movie.Id}",
            new MovieResponse(movie.Id, movie.Title, movie.Watched, user.Username, movie.CreatedAt));
    }

    private static async Task<Results<NoContent, NotFound>> Update(
        int id, UpdateMovieRequest request, AppDbContext db, CancellationToken ct)
    {
        var updated = await db.Movies.Where(m => m.Id == id)
            .ExecuteUpdateAsync(s => s.SetProperty(m => m.Watched, request.Watched), ct);
        return updated == 0 ? TypedResults.NotFound() : TypedResults.NoContent();
    }

    private static async Task<Results<NoContent, NotFound>> Remove(int id, AppDbContext db, CancellationToken ct)
    {
        var deleted = await db.Movies.Where(m => m.Id == id).ExecuteDeleteAsync(ct);
        return deleted == 0 ? TypedResults.NotFound() : TypedResults.NoContent();
    }
}
