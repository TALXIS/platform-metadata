# Working on TALXIS Platform Metadata

Instructions for every agent and session in this repository.

## Required reading

| Order | Document | Content |
|---|---|---|
| 1 | [docs/direction.md](docs/direction.md) | Purpose, ownership, principles, review checklist. Takes precedence over an issue, a pull request description or another document |
| 2 | [docs/glossary.md](docs/glossary.md) | One term for each concept, shared with the backend and the frontend |
| 3 | [docs/architecture.md](docs/architecture.md), [docs/effective-metadata.md](docs/effective-metadata.md) | Intended design |
| 4 | [docs/code-rules.md](docs/code-rules.md) | Code rules and the checks that enforce them |
| 5 | [docs/roadmap.md](docs/roadmap.md) | Milestones in order, budgets |
| 6 | [docs/conformance.md](docs/conformance.md), [docs/gaps.md](docs/gaps.md) | Where the code stands against Dataverse and against the design |
| 7 | [docs/usage.md](docs/usage.md), [docs/data-migration.md](docs/data-migration.md), [docs/query.md](docs/query.md) | How to use the packages as they are |

The first four describe the intended design and carry no status. Conformance and gaps say where the code stands
against it. The usage and package pages document the API as it is. What is in progress is in the issue tracker.

## Rules

- DO answer in the pull request description the items of the review checklist in `docs/direction.md` that apply. If
  the change does not serve the direction but a consumer is blocked, say so and name what will replace it
- DO search before adding a helper, a type or a validation rule, and use or extend the one that exists. Writing again
  what exists is the most common defect in this repository
- DO NOT weaken a check to pass it: no suppressions, no edits to banned symbol lists, baselines or analyzer
  configuration
- DO change the design when a check blocks a change. If the check seems wrong, say so in the pull request and leave it
  failing
- DO move work that belongs across a seam (a command, a template, a process, data storage, rendering) to the
  repository that owns it
- DO back a claim about how Dataverse orders solution layers, merges, imports or validates with its documentation or a
  fixture recorded from an environment. A behavior without either goes into `docs/conformance.md` as observed or
  assumed before code depends on it
- DO list a breaking change to a public API in the pull request, with the matching change for the consumers
- DO use synthetic test fixtures. The repository is public
- DO NOT put customer names, project codes or solution content in code, fixtures, issues, pull requests or commit
  messages
- DO NOT write into a design document what is implemented, in progress or planned for a date. Where the code stands
  against the design goes in `docs/conformance.md` and `docs/gaps.md`; how to use a package as it is goes in the usage
  and package pages; who works on what and when goes in issues
- DO change the rows of `docs/conformance.md` and `docs/gaps.md` in the pull request that changes what they say, and
  name the row in the issue and in the pull request
- DO update the design document in the same pull request as a change to the design

## Build and test

```sh
dotnet build
dotnet test
node eng/check-terms.mjs README.md AGENTS.md CONTRIBUTING.md docs --exclude 'docs/reference-*.md' --exclude docs/usage.md --exclude docs/data-migration.md --exclude docs/query.md
```

Requires the .NET 10 SDK and Node.js. Continuous integration runs all three on every pull request. The last one checks
that the documents use the terms of `docs/glossary.md`.
