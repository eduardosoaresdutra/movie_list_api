# Movie list API

The API for our shared movie list. .NET 10, EF Core and Postgres on Neon, with JWT sign-in. The web app is in [movie_list_app](https://github.com/eduardosoaresdutra/movie_list_app).

## Set up

You need the .NET 10 SDK or later, the .NET 10 runtime, and the [Neon CLI](https://neon.com/docs/cli/install).

1. Run `neon link` to connect the folder to the Neon project. It writes the database URLs to `.env.local`.
2. Add `JWT_SIGNING_KEY` to `.env.local`. See `.env.example`.
3. Run `dotnet tool restore`, then `dotnet ef database update --project MovieList.Api` to create the tables.
4. Run `dotnet run --project MovieList.Api`.

The API listens on http://localhost:5080. In development, Scalar UI is at http://localhost:5080/scalar.

## Change the database

Edit the models in `MovieList.Api/Data/AppDbContext.cs`, then run:

```
dotnet ef migrations add <Name> --project MovieList.Api --output-dir Data/Migrations
dotnet ef database update --project MovieList.Api
```

The API uses the pooled `DATABASE_URL`. Migrations use the direct `DATABASE_URL_UNPOOLED`.
