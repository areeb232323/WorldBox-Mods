# Contributing

Thank you for your interest in contributing to WorldBoxMods!

## Development Setup

1. Install the [.NET Framework 4.8 Developer Pack](https://dotnet.microsoft.com/download/dotnet-framework/net48)
2. Install [WorldBox](https://store.steampowered.com/app/1206560/WorldBox__God_Simulator/) from Steam
3. Subscribe to [NeoModLoader](https://steamcommunity.com/sharedfiles/filedetails/?id=3080294469)
4. Clone this repository
5. Run `dotnet build` to verify everything compiles

## Code Style

- Use XML documentation comments on all public classes and methods
- Meaningful names: `CalculateTradeRouteProfit()` not `CalcTRP()`
- No magic numbers — use named constants or config values
- Single Responsibility: each class does one thing well
- Wrap game API calls in try-catch (they can change between versions)

## Commit Messages

We use [Conventional Commits](https://www.conventionalcommits.org/):

```
feat: add coral reef biome generation
fix: prevent rivers from crossing mountain peaks
docs: update architecture diagram with trade system
refactor: extract pathfinding into shared utility
perf: cache coastal city detection results
```

## Pull Requests

1. Create a feature branch from `main`
2. Write descriptive commit messages
3. Ensure `dotnet build` passes with zero warnings
4. Update CHANGELOG.md
5. Open a PR with a clear description of changes

## Reporting Issues

Use GitHub Issues with the following labels:
- `bug` — Something isn't working
- `feature` — New feature request
- `worldbox-update` — Compatibility issue with a game update
