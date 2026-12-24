using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using MovieList.Api;
using MovieList.Application.Auth;
using MovieList.Application.Groups;
using MovieList.Application.Movies;
using MovieList.Infrastructure;
using MovieList.Infrastructure.Persistence;
using MovieList.Infrastructure.Security;
using Scalar.AspNetCore;

NeonConnection.LoadEnvFile();

// `dotnet run --project MovieList.Api -- update-database` updates the database instead of starting the API.
if (args is ["update-database"])
{
    Console.WriteLine($"Updating the database on the Neon branch {Environment.GetEnvironmentVariable("NEON_BRANCH")}.");
    var added = await DatabaseUpdater.UpdateAsync(NeonConnection.FromEnvironment("DATABASE_URL_UNPOOLED"));
    foreach (var change in added) Console.WriteLine($"Applied {change}");
    Console.WriteLine("Done. The tables and the stored procedures are up to date.");
    return;
}

var builder = WebApplication.CreateBuilder(args);

var tokens = new JwtTokens(Environment.GetEnvironmentVariable("JWT_SIGNING_KEY"));
builder.Services.AddInfrastructure(tokens);
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IGroupService, GroupService>();
builder.Services.AddScoped<IMovieService, MovieService>();

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(options =>
{
    options.MapInboundClaims = false;
    options.TokenValidationParameters = tokens.ValidationParameters;
    options.Events = new JwtBearerEvents { OnMessageReceived = SessionCookie.ReadToken };
});
builder.Services.AddAuthorization();
builder.Services.AddAuthRateLimit();

builder.Services.AddValidation();
builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddProblemDetails();
builder.Services.AddOpenApi(options => options.AddJwtSecurity());

var app = builder.Build();

app.UseExceptionHandler(new ExceptionHandlerOptions
{
    // A request the API cannot read is the sender's mistake, not a server error.
    StatusCodeSelector = e => e is BadHttpRequestException bad ? bad.StatusCode : StatusCodes.Status500InternalServerError,
});
app.UseStatusCodePages();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference(options => options
        .WithTitle("Movie List API")
        .AddPreferredSecuritySchemes("Bearer")
        .HideDeveloperTools());
}

app.MapAuthEndpoints();
app.MapGroupEndpoints();
app.MapMovieEndpoints();

app.Run();
