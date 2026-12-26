# Movie list API

The .NET 10 API. The README has the setup, the architecture and how to change the database. The web app is in the `movie_list_app` repository.

## Never assume, always ask

- Never fill a gap in the requirements with a guess. When something is missing, unclear or contradictory, stop and ask before you write any code that depends on it.
- This covers business rules, validation and limits, who can do what, status codes and error messages, changes to tables, and which database a command should run on.
- Look in the code and the README first. Ask about whatever they don't answer, even if one answer seems obvious.
- Ask all your open questions together, and give the options you see for each one.
- Don't assume how existing code, a library or the database behaves. Read it or run it.

## Check every change

After every code change, run these in order and fix what they report:

1. `dotnet format` formats the code and fixes the style problems it can.
2. `dotnet format --verify-no-changes` is the linter. It must find nothing.
3. `dotnet build -warnaserror` checks types and nullability. It must pass with no warnings.
4. `dotnet test` must pass.

- Fix the cause. Don't turn off a rule, skip a test, or use `#pragma warning disable` to get past a check without asking first.
- A change isn't done while any of these fails. If you couldn't run one, say which and why.
