# Contributing

Read [docs/design/README.md](docs/design/README.md) first. It says what this repository is for and how reviewers judge a
change. [docs/roadmap.md](docs/roadmap.md) gives the order of milestones. The design documents, which
[AGENTS.md](AGENTS.md) lists, describe the intended design. Where the code stands is in [docs/gaps.md](docs/gaps.md),
and a pull request that changes where the code stands changes the matching row there. Who works on what belongs in
issues and pull requests.

## Development Setup

### Prerequisites
- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) (for building and running tests)
- Git

### Build
```sh
dotnet build
```

### Test
```sh
dotnet test
```

<!-- K037 -->
## Build and test

```sh
dotnet build
dotnet test
```

Requires the .NET 10 SDK. Continuous integration runs both commands on every pull request. The build also holds
C# type names and the documents to `docs/platform/glossary.md` (TXA001 to TXA003).
