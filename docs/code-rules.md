# Code rules

This document lists the rules the code in this repository follows and the check that enforces each.
[direction.md](direction.md) states what this repository is for and [architecture.md](architecture.md) how it is put
together.

## Enforcement

Most of the code is written by coding agents, in sessions that do not know of each other. An agent follows the code
it sees and the errors it gets more reliably than a document.

- DO enforce every rule in this document by a check that fails the build or the tests. A rule without a check is
  advice ([Advice](#advice))
- DO name in a failure the API to use or the place the code belongs, and link to the rule
- DO run every check with `dotnet build` and `dotnet test`, offline, the same on a developer's machine, in an agent's
  container and in continuous integration
- DO NOT weaken a check to make a change pass ([Rule protection](#rule-protection))
- DO prefer the strongest kind of check that can express the rule

| Strength | Kind | Mechanism |
|---|---|---|
| 1 | Structure | What the compiler cannot reach cannot be misused: project references, visibility, and collaborators that are passed in |
| 2 | Analyzers | Build errors with a code: banned symbols for each tier, the public API files, the platform's analyzers, and this repository's own analyzers for rules nothing else can express |
| 3 | Contract tests | One suite for each principle, written once against the registries. Whatever is registered is tested: a new component type, format, metadata source or validation rule is covered the moment it exists |
| 4 | Ratchets | For a measure that cannot be zero yet, a checked-in baseline that may only go down |

## Tiers

The tiers and what each may know are in [architecture.md](architecture.md#structure).

| Rule | Check |
|---|---|
| A nupkg references only nupkgs in the tiers below it. | Project references; a build check on the reference graph. |
| Core has no dependencies. | A build check: no reference to a nupkg that reaches a consumer. |
| Core touches no files, network, console, environment, clock or random source, and no XML. | Banned symbols for core. |
| Core is safe for trimming and ahead-of-time compilation. | The trimming and ahead-of-time analyzers, as errors. |
| A Dataverse component type code, system entity or system attribute appears only in the Dataverse runtime profile and in formats of Dataverse solutions. | An analyzer. |
| A file path, file name, folder layout or element name of a format appears only in the format package of that format. | Banned symbols outside format packages; an analyzer for path parameters in public APIs. |
| Files are read and written only through a file set. | Banned symbols: the file system types are available to one class. |
| Production assemblies do not see each other's internals. What one nupkg needs from another is public contract, the same contract an extension gets. | A test over `InternalsVisibleTo`. |
| The kernel does not reference the neighboring libraries, a process host, a transport, MSBuild or a command line library. | The reference graph check; banned namespaces. |
| Nothing is static and mutable. Registries, rule sets, file sets and clocks are passed in. | An analyzer for static state. |

## Single ownership

Duplication is the main defect in this code. An agent that cannot find the existing helper writes a new one, and the
two then drift.

- DO give every piece of knowledge one owner, the lowest tier that may know it: a rule of the solution framework, a
  fact about Dataverse, a detail of a file layout, a helper
- DO ban a low-level API that invites a second implementation everywhere but in its one home, and name the home in the
  error. This covers reading files, loading XML, comparing names and component instance ids, normalizing identifiers,
  resolving labels, and detecting line endings and encodings
- DO NOT clone code. Bodies of code that are the same once names and literals are ignored fail the build within a
  nupkg and the checks across nupkgs
- DO NOT add a member for each component type. Behavior that depends on the type is reached through its
  component type definition or its registry entry; a `switch` or a chain of type tests over component types outside a
  format package is an error
- DO NOT keep dead code or compatibility shims. An unused member is an error, and code that nothing calls is deleted
- DO share fixtures and builders between tests. A test states what is particular to it

The same holds across repositories.

- DO ask the kernel for what a consumer needs from the metadata. What the kernel lacks, the kernel gains; the consumer
  does not derive it from the files
- DO NOT parse or patch solution files outside the kernel. The kernel publishes its analyzers as a nupkg, so that a
  build SDK, a command line tool or a template pack can hold itself to this rule

## SOLID

| Principle | What it means here | Check |
|---|---|---|
| Single responsibility | A nupkg has one tier. A class does one thing for one component type: it reads, or writes, or checks. Each type has one folder in each nupkg, with the same name everywhere. | Limits on the size, complexity and coupling of a type and a method; namespace matches folder. |
| Open for extension, closed for change | Adding a component type, a validation rule, a format, a metadata source or a runtime profile adds files and changes none outside its own folder. | No per-type branching (above); the contract tests pick up what is registered; a test registers a type the kernel has never seen and runs them on it. |
| Substitution | Every component type, format and metadata source passes the same contract tests. No caller asks which kind it has. | The contract tests; an analyzer for type tests on metadata classes outside their own folder. |
| Interface segregation | Contracts are small. What only some types have, such as merging or component elements, is a separate interface. A validation rule receives read-only access to what it declared, not the workspace. | The public API files; the rule entry point offers nothing else. |
| Dependency inversion | Core defines the contracts; formats, metadata sources and runtime profiles implement them. Collaborators are passed in, never created or looked up. | The reference graph; the static state analyzer; banned ambient APIs. |

## Names

- DO name a type, a member, a namespace, a folder and a nupkg after the term [glossary.md](glossary.md) gives for
  the concept, in its column "In code"
- DO follow Dataverse's SDK and Web API where they name the concept: `EntityMetadata`, `AttributeMetadata`,
  `OptionSetMetadata`, `RootComponent`
- DO NOT use a word of the table "Words never used alone" outside the identifiers that table allows. The analyzer in
  `eng/Analyzers` reports it as TXA001. `eng/GlossaryBaseline.txt` lists the names that broke the rule when it was
  introduced; it only shrinks, and TXA002 reports a line that no longer matches
- DO keep the documents to the same terms. The same analyzer reports a document that breaks them as TXA003

## Layout

- DO name the folder and namespace of a component type in the plural, after the type
- DO keep child types and component elements in the folder of their parent
- DO use the same folder name for a type in every nupkg
- DO NOT use static abstract members in core

## Public API

- DO keep a member internal unless it is meant to be used. Everything public is a promise to consumers
- DO list the public surface of every nupkg in a file in the repository, so that a change to it is a line in a diff
  that a reviewer sees
- DO declare a breaking change. A released nupkg is compared with the previous release, and an undeclared
  incompatible change fails
- DO document every public member. A missing documentation comment is an error
- DO label every public API as stable, preview or experimental. The compatibility check covers stable APIs
- DO announce the removal of a stable API one release ahead, with its replacement

## Diagnostics

- DO give every validation rule the kernel reports one descriptor: its code, title and default severity
- DO keep a code unique and within its owner's range
- DO keep the existing families: `TXM` for validation, `TXQ` for queries, `FLOW` for flows, `TXA` for the analyzers of
  this repository. Other repositories own
  `TXB` (the backend), `TXF` (the frontend) and `TXC` (the command line); none is issued here
- DO give an extension a prefix of its own
- DO take a code number when the pull request merges
- DO set severity per code, by build settings and by validator options. The kernel has error and warning only
- DO NOT change the meaning of a code, remove it or reuse it. Shipped codes are listed in a file, and removing or
  reusing one fails a test

## Ratchets

A measure that cannot be made zero in one step is held by a baseline file, the list of current violations. The check
fails when the list grows or names something that no longer violates, so the count only falls and the baseline is
always exact.

- DO use a ratchet for existing debt only
- DO NOT add a baseline entry for new code

## Rule protection

- DO NOT switch a check off to make it pass
- DO NOT suppress a diagnostic. `#pragma warning disable`, `SuppressMessage` and `NoWarn` are counted, and the count
  is itself a ratchet
- DO change banned symbol lists, analyzer configuration, baselines, the public API files and the analyzers only with
  their owner's review
- DO change the design when a check blocks a change; the check is probably right. If it is wrong, say so in the pull
  request and leave it failing for the owner to decide
- DO add a new code rule together with its check, in the same change

## Advice

The following is not enforced and is therefore advice.

- DO name things as Dataverse's SDK and Web API name them
- DO explain why in a comment. AVOID explaining what
- CONSIDER deleting code in preference to adding it
- DO search for the helper that exists before writing one
