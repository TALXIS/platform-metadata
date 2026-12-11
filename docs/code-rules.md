<!-- K396 -->
# Code rules

This document lists the rules the code in this repository follows and the check that enforces each.
[direction.md](design/README.md) states what this repository is for and [architecture.md](design/README.md) how it is put
together.

<!-- K397 -->
## Enforcement

Most of the code is written by coding agents, in sessions that do not know of each other. An agent follows the code
it sees and the errors it gets more reliably than a document.

<!-- K398 -->
- DO enforce every rule in this document by a check that fails the build or the tests. A rule without a check is
  advice ([Advice](#advice))
<!-- K399 -->
- DO name, in the message of a failing check, the API to use or the place the code belongs, and link to the rule
<!-- K400 -->
- DO run every check with `dotnet build` and `dotnet test`, offline, the same on a developer's machine, in an agent's
  container and in continuous integration
<!-- K402 -->
- DO prefer the strongest kind of check that can express the rule

<!-- K403 -->
| Strength | Kind | Mechanism |
|---|---|---|
| 1 | Structure | What the compiler cannot reach cannot be misused: project references, visibility, and collaborators that are passed in |
| 2 | Analyzers | Build errors with a code: banned symbols for each tier, the public API files, the .NET SDK's analyzers, and this repository's own analyzers for rules nothing else can express |
| 3 | Contract tests | One suite for each property that everything registered must have, such as a format writing an unchanged solution back byte for byte, written once against the registries of component types, formats, metadata sources and validation rules. Whatever is registered is tested: a new component type, format, metadata source or validation rule is covered the moment it exists |
| 4 | Ratchets | For a measure that cannot be zero yet, a checked-in baseline that may only go down |

<!-- K404 -->
## Tiers

The tiers and what each may know are in [architecture.md](design/structure/nupkgs.md#structure).

<!-- K405 -->
| Rule | Check |
|---|---|
| A nupkg references only nupkgs in the tiers below it. | Project references; a build check on the reference graph. |
| The core package depends on no nupkg. | A build check: no nupkg dependency that flows on to consumers. |
| The core package touches no files, network, console, process environment, clock or random source, and no XML. | Banned symbols for the core package. |
| The core package is safe for trimming and ahead-of-time compilation. | The trimming and ahead-of-time analyzers, as errors. |
| A Dataverse component type code, system entity or system attribute appears only in the Dataverse runtime profile and in the format packages of Dataverse solutions. | An analyzer. |
| A file path, file name, folder layout or XML element name of a format appears only in the format package of that format. | Banned symbols outside format packages; an analyzer for path parameters in public APIs. |
| Files are read and written only through a file set. | Banned symbols: only one class may use the C# types of the file system. |
| Production assemblies do not see each other's internals. What one nupkg needs from another is public API, the same public API an extension gets. | A test over `InternalsVisibleTo`. |
| The kernel does not reference the libraries for neighboring concerns, a process host, a transport, MSBuild or a command line library. | The reference graph check; banned namespaces. |
| Nothing is static and mutable. Registries, rule sets, file sets and clocks are passed in. | An analyzer for static state. |

<!-- K406 -->
## Single ownership

Duplication is the main defect in the code of this repository. An agent that cannot find the existing helper writes
a new one, and the two then drift.

<!-- K407 -->
- DO give every piece of knowledge one home, the lowest tier that may know it: a rule of the solution framework, a
  fact about Dataverse, a detail of a file layout, a helper
<!-- K408 -->
- DO ban a low-level API that invites a second implementation everywhere but in its one home, and name the home in the
  message of the ban. This covers reading files, loading XML, comparing names and component instance ids, normalizing
  identifiers, resolving labels, and detecting line endings and encodings
<!-- K409 -->
- DO NOT clone code. Bodies of code that are the same once identifier names and literals are ignored fail the build
  within a nupkg and the checks across nupkgs
<!-- K410 -->
- DO NOT add a member for each component type. Behavior that depends on the component type is reached through its
  component type definition or its registry entry; a `switch` or a chain of C# type tests over component types outside
  a format package is an error
<!-- K411 -->
- DO NOT keep dead code or compatibility shims. An unused member is an error, and code that nothing calls is deleted
<!-- K412 -->
- DO share fixtures and builders between tests. A test states what is particular to it

<!-- K142 -->
- DO give every piece of knowledge one home, in code as in documents ([code rules](code-rules.md))

<!-- K416 -->
## SOLID

| Principle | What it means here | Check |
|---|---|---|
| Single responsibility | A nupkg belongs to one tier. A class does one thing for one component type: it reads, or writes, or checks. Each component type has one folder in each nupkg, with the same name everywhere. | Limits on the size, complexity and coupling of a C# type and a method; namespace matches folder. |
| Open for extension, closed for change | Adding a component type, a validation rule, a format, a metadata source or a runtime profile adds files and changes none outside its own folder. | No branching per component type (above); the contract tests pick up what is registered; a test registers a component type the kernel has never seen and runs the contract tests on it. |
| Substitution | Every component type, format and metadata source passes the same contract tests. No caller asks which kind it has. | The contract tests; an analyzer for C# type tests on metadata classes outside their own folder. |
| Interface segregation | Interfaces are small. What only some component types have, such as merging or component elements, is a separate interface. A validation rule receives read-only access to what it declared it needs, not the workspace. | The public API files; the entry point of a validation rule offers nothing else. |
| Dependency inversion | The core package defines the C# types that formats, metadata sources and runtime profiles implement. Collaborators are passed in, never created or looked up. | The reference graph; the static state analyzer; banned ambient APIs. |

## Layout

<!-- K421 -->
- DO name the folder and namespace of a component type in the plural, after the component type
<!-- K422 -->
- DO keep the component types of subcomponents, and component elements, in the folder of their parent component type
<!-- K423 -->
- DO use the same folder name for a component type in every nupkg
<!-- K424 -->
- DO NOT use static abstract members in the core package

## Public API

<!-- K425 -->
- DO keep a member internal unless it is meant to be used. Everything public is a promise to consumers
<!-- K426 -->
- DO list the public surface of every nupkg in a file in the repository, so that a change to it is a line in a diff
  that a reviewer sees
<!-- K427 -->
- DO declare a breaking change. A check compares a released nupkg with its previous release and fails on an
  undeclared incompatible change
<!-- K428 -->
- DO document every public member. A missing documentation comment is an error
<!-- K429 -->
- DO label every public API as stable, preview or experimental. The compatibility check covers stable APIs
<!-- K430 -->
- DO announce the removal of a stable API one release ahead, with its replacement

<!-- K736 -->
- C# types are sealed and read-only unless they are options; enums only ever gain values.

## Diagnostics

<!-- K438 -->
## Ratchets

A measure that cannot be made zero in one step is held by a baseline file, the list of current violations. The
ratchet's check fails when the list grows or names something that no longer violates, so the count only falls and the
baseline is always exact.

<!-- K439 -->
- DO use a ratchet for existing debt only
- DO NOT add a baseline entry for new code

## Rule protection

<!-- K445 -->
## Advice

The following is not enforced and is therefore advice.
