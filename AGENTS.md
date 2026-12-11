# Working on TALXIS Platform Metadata

Instructions for every coding agent and every agent session that works in this repository.

## Required reading

| Order | Document | Content |
|---|---|---|
| 1 | [docs/direction.md](docs/direction.md) | Purpose, ownership, principles, review checklist. Takes precedence over an issue, a pull request description or another document |
| 2 | [docs/glossary.md](docs/glossary.md) | One term for each concept, shared with the backend and the frontend |
| 3 | [docs/architecture.md](docs/architecture.md), [docs/effective-metadata.md](docs/effective-metadata.md) | Intended design |
| 4 | [docs/code-rules.md](docs/code-rules.md) | Code rules and the checks that enforce them |
| 5 | [docs/roadmap.md](docs/roadmap.md) | Milestones in order, budgets for time and size |
| 6 | [docs/conformance.md](docs/conformance.md), [docs/gaps.md](docs/gaps.md) | Where the code stands against Dataverse and against the design |
| 7 | [docs/usage.md](docs/usage.md), [docs/data-migration.md](docs/data-migration.md), [docs/query.md](docs/query.md) | How to use the nupkgs as they are |

The documents of the first four rows describe the intended design and do not state the status of the code.
`docs/conformance.md` and `docs/gaps.md` say where the code stands against the design. `docs/usage.md` and the
documents of single nupkgs (row 7) describe the public API as it is. What is in progress is in the issue tracker.

## Rules

- DO answer in the pull request description the items of the review checklist in `docs/direction.md` that apply. If
  the change does not follow `docs/direction.md` but a consumer is blocked without it, say so and name what will
  replace the change
- DO search before adding a helper, a C# type or a validation rule, and use or extend the one that exists. Writing
  again what exists is the most common defect in this repository
- DO NOT weaken a check to pass it: no suppressed diagnostics, no edits to banned symbol lists, baselines or analyzer
  configuration
- DO redesign the change when a check blocks it. If the check seems wrong, say so in the pull request and leave the
  check failing
- DO move work that belongs on the other side of a seam of `docs/direction.md` (a command, a template, a process, data
  storage, rendering) to the repository that owns it
- DO back a claim about how Dataverse orders or merges solution layers, imports solutions or validates them with
  Dataverse's documentation or a fixture recorded from a Dataverse environment. A behavior without either goes into
  `docs/conformance.md` as observed or assumed before code depends on it
- DO list a breaking change to a public API in the pull request, with the matching change for the consumers
- DO use synthetic test fixtures. The repository is public
- DO NOT put customer names, project codes or the content of customers' solutions in code, fixtures, issues, pull
  requests or commit messages
- DO NOT write into a design document what is implemented, in progress or planned for a date. Where the code stands
  against the design goes in `docs/conformance.md` and `docs/gaps.md`; how to use a nupkg as it is goes in
  `docs/usage.md` and the documents of single nupkgs; who works on what and when goes in issues
- DO change the rows of `docs/conformance.md` and `docs/gaps.md` in the pull request that changes what they say, and
  name the row in the related issue and in the pull request
- DO update the design document in the same pull request as a change to the design

## Build and test

```sh
dotnet build
dotnet test
```

Requires the .NET 10 SDK. Continuous integration runs both commands on every pull request. The build also holds
C# type names and the documents to `docs/glossary.md` (TXA001 to TXA003).
