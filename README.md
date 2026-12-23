# Movie list API

The API for our shared movie list. .NET 10, EF Core and Postgres on Neon, with JWT sign-in. The web app is in [movie_list_app](https://github.com/eduardosoaresdutra/movie_list_app).

## Set up

You need the .NET 10 SDK or later, the .NET 10 runtime, and the [Neon CLI](https://neon.com/docs/cli/install).

1. Run `neon link` to connect the folder to the Neon project. It writes the production database URLs to `.env.local`.
2. Run `neon env pull --branch dev --file .env.dev.local` to get the URLs of the `dev` branch.
3. Add a `JWT_SIGNING_KEY` to each of the two files. See `.env.example`.
4. Run `dotnet tool restore`, then [update the database](#update-a-database) to create the tables.
5. Run `dotnet run --project MovieList.Api`.

The API listens on http://localhost:5080. Scalar UI is at http://localhost:5080/scalar.

## Choose the database

There are two run profiles. In Visual Studio, pick one from the list next to the start button.

| Profile | Database | Settings file |
| - | - | - |
| `Dev database` (default) | The Neon branch `dev` | `.env.dev.local` |
| `Production database` | The Neon branch `production` | `.env.local` |

On the command line, add the profile's name: `dotnet run --project MovieList.Api --launch-profile "Production database"`.

A profile does not start if its file is missing, so a dev run never ends up on production. Git ignores both files, because they hold passwords.

## How the code is organised

The API uses hexagonal architecture. The core knows nothing about HTTP or the database. It talks to them through interfaces (ports), and the projects around it plug in the real thing (adapters).

| Project | Role |
| - | - |
| `MovieList.Domain` | The entities and their rules |
| `MovieList.Application` | The use cases (`IAuthService`, `IGroupService`, `IMovieService`), and in `Ports` what they need from outside |
| `MovieList.Infrastructure` | Adapters the core calls: EF Core and Postgres, password hashing, JWTs |
| `MovieList.Api` | The adapter that calls the core: HTTP endpoints, and `Program.cs`, which wires everything together |
| `MovieList.UnitTests` | xUnit tests, with Moq standing in for the ports |

`MovieList.Domain` depends on nothing, and `MovieList.Application` only on `MovieList.Domain`.

Open `MovieList.slnx` in Visual Studio, with `MovieList.Api` as the startup project.

## How it works

- An account has an email, a username and a password. People sign in with the email. Other members only ever see the username.
- Sign-in puts a JWT in an `HttpOnly` cookie. The API also accepts it as a bearer token. In Scalar, call `POST /api/auth/login` once and the other endpoints work.
- Five wrong passwords in a row lock an account for 15 minutes.
- Members of a group see its movies, add more, vote on them and invite others by username.
- Everyone has one vote per movie, from 0 to 5. The list goes from the highest average vote to the lowest. Movies without votes come next, and watched movies last.
- Images can be JPEG, PNG, WebP or GIF, up to 2 MB. They are stored in Postgres.

## Test

```
dotnet test
```

Every pull request runs the build, the unit tests and `dotnet format --verify-no-changes` on GitHub Actions. See `.github/workflows/pull-request.yml`. If the formatting check fails, run `dotnet format` and commit the result.

## Change the database

Edit the entities in `MovieList.Domain` and their mapping in `MovieList.Infrastructure/Persistence/AppDbContext.cs`, then run:

```
dotnet ef migrations add <Name> --project MovieList.Infrastructure --output-dir Persistence/Migrations
```

### Update a database

`dotnet ef` does not use the run profiles. Without `ENV_FILE` it updates production, so update `dev` first and try the change there. In PowerShell:

```
$env:ENV_FILE = ".env.dev.local"
dotnet ef database update --project MovieList.Infrastructure
```

Then do the same with `.env.local` for production.

The API uses the pooled `DATABASE_URL`. Migrations use the direct `DATABASE_URL_UNPOOLED`.
