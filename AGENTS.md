# AGENTS.md: AkkoBot

AkkoBot: a moderation Discord bot written in C# (.NET 11) with DSharpPlus 5. The `next` branch is a complete rewrite of the bot, so most of the features listed in `README.md` don't exist in it yet. Don't assume they do.

---

## Layout

- `AkkoApp/`: the executable. `Program.cs` creates the host, and creates a new one each time the bot restarts.
- `AkkoBot/`: the bot itself, as a library.
  - `Common/`: constants, paths (`AkkoEnvironment`) and log templates.
  - `Core/`: `Bot` (the hosted service that connects to Discord), configuration, logging and bot services.
  - `Discord/`: commands (`Commands/Modules/`) and event handlers (`Events/`).
  - `Extensions/`: extension methods. `ServiceCollectionExt` registers DSharpPlus and the commands.
- `AkkoTests/`: xUnit tests.
- `Directory.Build.props`: settings shared by all projects, including the target framework and the version. Don't repeat them in the `.csproj` files.
- `.github/workflows/`: `tests.yml` runs the tests and CodeQL, `publish_release.yml` attaches the binaries to a GitHub release, and `dotnet.yml` and `codeql.yml` only provide the README badges.

## Running the project

`dotnet run --project AkkoApp` from the root. The first run creates `Data/Config/credentials.yaml` next to the compiled binary and waits for a bot token to be added to it. `bot_config.yaml` and `log_config.yaml` are created in the same directory. The bot requests all gateway intents, so the privileged ones must be enabled in Discord's developer portal. Never commit a token or write one to a log.

The bot must never keep running while it is offline: it either reconnects or exits with a non-zero code. `Bot` enforces this, because DSharpPlus gives up silently when Discord rejects a connection.

## Testing

- `dotnet test` from the root. The tests must not access Discord: use `FakeDiscordApi` and `DisableGateway()`, as `BotTests` does.
- Build with `dotnet build -c Release` before finishing. Warnings, including code style, are only errors in the Release configuration, which is the one CI uses.

## Dependencies

- `DSharpPlus` and `DSharpPlus.Commands` must use the same nightly version. The `5.0.0` version of `DSharpPlus` on NuGet looks like the latest one, but it targets .NET 7 and has no matching `DSharpPlus.Commands`. Don't update to it.
- Services are registered with the `[Service<T>]` attribute from `Kotz.DependencyInjection`.

## Releases

Release tags must match `VersionPrefix` in `Directory.Build.props`, without a prefix or suffix (`0.5.0` for `0.5.0.0`). `AkkoConstants.BotVersion` must be updated separately.

## Code Style

`.editorconfig` and `CONTRIBUTING.md` define the code style. Don't change `.editorconfig` or suppress a rule to get a build to pass.

## Non-pessimized Code

Code should be non-pessimized: don't make the program do work it doesn't need to do, such as extra allocations, copies, conversions or lookups that a better-fitting type or signature would avoid.

Existing code is not a constraint. If the new code would be more maintainable or more performant with parts of the old code changed or removed, change or remove them and update the callers, instead of bending the new code around what is already there. For example, if a method returns `IReadOnlyList<T>` and the new code needs key-value pairs, make it return `IReadOnlyDictionary<T, U>`, not `IReadOnlyList<KeyValuePair<T, U>>`.

## Code Comments

In-line comments are for the *why*, not the *what* or the *how*: the *what* is already covered by a docstring (see `CONTRIBUTING.md`), and the *how* is already covered by the code itself. Reach for an in-line comment only to record a non-obvious reason: a hidden constraint, a workaround, a decision that would otherwise look arbitrary. This applies to all projects in the solution.

## Agent guidance

Verify acceptance criteria through the real seam (the host and the commands extension, with only Discord replaced by a fake), and report genuine blockers instead of working around them. Adding a new dependency (a NuGet package or any other external tool) always needs the user's go-ahead first; ask rather than adding one unilaterally to get unblocked.
