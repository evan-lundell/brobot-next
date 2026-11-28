# Brobot

Brobot is a fun Discord bot and companion web app for community engagement, scheduling, and server analytics. It can set reminders, run polls, manage hot ops, track message stats, coordinate Secret Santa groups, and handle other lightweight server utilities.

## Prerequisites

- .NET 11 SDK
- PostgreSQL and Seq running locally, or the development compose stack from this repo
- A GitHub personal access token with access to the private Blazored.Toast package source in `nuget.config`

## Package restore

The solution restores Blazored.Toast from GitHub Packages. The `github` source is already defined in `nuget.config`; you only need to supply credentials for it. Set them through an environment variable (for example in `~/.bashrc` or `~/.zshrc`) so the token never touches a file in the repo:

```bash
export NuGetPackageSourceCredentials_github="Username=YOUR_GITHUB_USERNAME;Password=YOUR_GITHUB_PAT"
```

The suffix after `NuGetPackageSourceCredentials_` must match the source key in `nuget.config` (`github`). Open a new shell (or `source` your profile) before running `dotnet restore`.

The PAT needs the `read:packages` scope.

Don't run `dotnet nuget update source github` locally without `--configfile` pointing outside the repo: it writes the credentials into the repo's `nuget.config`, where they could be committed.

## Local setup

1. Start the local services.

```bash
docker compose -f docker-compose.dev.yml up -d
```

1. Restore the solution.

```bash
dotnet restore brobot-next.sln
```

1. Set user secrets for the Brobot project.

```bash
cd src/Brobot
dotnet user-secrets set "Discord:BrobotToken" "YOUR_DISCORD_BOT_TOKEN"
```

At minimum, `Discord:BrobotToken` must be set. The app also validates the rest of the Discord, JWT, and external API settings at startup, so populate the remaining secrets in user-secrets as needed for your environment.

## Running

```bash
dotnet run --project src/Brobot/Brobot.csproj
```

You can disable parts of the app while debugging with:

```bash
dotnet run --project src/Brobot/Brobot.csproj -- --no-bot
dotnet run --project src/Brobot/Brobot.csproj -- --no-jobs
```

## Configuration

- Use `src/Brobot/appsettings.Sample.json` as the starting point for local config shape.
- Keep secrets out of appsettings files and store them with `dotnet user-secrets` instead.