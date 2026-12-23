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
