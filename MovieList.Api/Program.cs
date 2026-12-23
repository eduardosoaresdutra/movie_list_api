using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using MovieList.Api;
using MovieList.Api.Auth;
using MovieList.Api.Data;
using MovieList.Api.Movies;
using Scalar.AspNetCore;

NeonConnection.LoadEnvFile();

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<AppDbContext>(options => options.UseNpgsql(
    NeonConnection.FromEnvironment("DATABASE_URL"),
    // Neon suspends an idle database, so the first query after a pause may need a retry.
    npgsql => npgsql.EnableRetryOnFailure()));

var tokens = new JwtTokens(Environment.GetEnvironmentVariable("JWT_SIGNING_KEY"));
builder.Services.AddSingleton(tokens);
builder.Services.AddSingleton<IPasswordHasher<User>, PasswordHasher<User>>();
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(options =>
{
    options.MapInboundClaims = false;
    options.TokenValidationParameters = tokens.ValidationParameters;
});
builder.Services.AddAuthorization();

builder.Services.AddValidation();
builder.Services.AddProblemDetails();
builder.Services.AddOpenApi(options => options.AddJwtSecurity());

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();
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
app.MapMovieEndpoints();

app.Run();
