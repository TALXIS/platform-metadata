# Contributing

Read [docs/direction.md](docs/direction.md) first. It says what this repository is for and how a change is judged.
[docs/roadmap.md](docs/roadmap.md) gives the order of milestones. The documents describe the intended design. Where
the code stands is in [docs/conformance.md](docs/conformance.md) and [docs/gaps.md](docs/gaps.md), and a pull request
that changes it changes the row. Who works on what belongs in issues and pull requests.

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

## Project Structure

```
src/
  TALXIS.Platform.Metadata/           — The core package (netstandard2.0)
docs/
  direction.md                        — Why this exists, what it owns, how a change is judged
  architecture.md                     — The tiers, component types, formats, metadata sources, the workspace
  effective-metadata.md               — Solution layers, effective metadata, dependencies, changes, process hosts
  code-rules.md                       — The rules the code follows and the checks that enforce them
  roadmap.md                          — Milestones in order, and the budgets
  conformance.md                      — Dataverse behavior, row by row: proven, built, differs, absent, open
  gaps.md                             — What the design asks for and the code does not do, by milestone
  glossary.md                         — The terms of these documents, one meaning each
  usage.md                            — Examples of the current API
tests/
  TALXIS.Platform.Metadata.Tests/     — Unit and roundtrip tests
```

## Design Guidelines

### Roundtrip safety is non-negotiable
The SolutionPackager format package must pass: `Load(file) → Save(file) = zero byte diff`. Unknown XML elements and
attributes must be preserved, not dropped.

### No external dependencies
The core package must depend only on `System.*` namespaces. No Dataverse SDK, no HTTP clients, no database drivers.
Consumers bring their own I/O.

### netstandard2.0
The library must target netstandard2.0 for maximum consumer compatibility (MSBuild tasks, template scripts, CLI, the
backend).

### Component types are extensible
New component types should be addable without modifying existing code. See "Component types" in
[docs/architecture.md](docs/architecture.md).
