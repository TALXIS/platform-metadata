# Workspace

The solutions being built and every solution they depend on, which the kernel reads, checks and changes together without
an environment.

<!-- K089 -->
### 3. Whole-workload workspace

A solution is meaningful only with what it builds on: the runtime's own solutions, other vendors' solutions and the
other solutions of the same workload.

<!-- K240 -->
### Workspace

A workspace is everything needed to know what a workload amounts to: the solutions being built and every solution
they depend on.

## Example

## How it works

<!-- K241 -->
### Solutions in a workspace

| Kind | Meaning |
|---|---|
| Solution being built | A solution project in source control. It can be changed |
| Reference solution | Everything else the solutions being built depend on: Dataverse's own solutions, other vendors' solutions, and solutions of the same organization built elsewhere. Read-only, with its solution layers below those of the solutions that depend on it, never deployed from the workspace |

<!-- K242 -->
### Dependency declaration

A solution project declares its direct dependencies the way any project does: a project reference to a solution in the
same repository, or a reference to a solution nupkg. It does not list what its dependencies depend on.

<!-- K251 -->
### Coverage

A lookup answers found, not found, or unknown. Unknown means the loaded metadata does not cover the question: a
dependency is missing from the workspace, or a reference solution nupkg or a capture is partial. Each loaded solution
records its coverage.

<!-- K319 -->
| Property | Meaning |
|---|---|
| Covered | A lookup answers found, not found or unknown ([coverage](#coverage)) |

## Rules

<!-- K090 -->
- DO bring every solution that a solution depends on into the workspace, through a declared project reference or a
  reference to a solution nupkg, in the solution layers below the solutions that depend on it

<!-- K091 -->
- DO treat a solution that the workspace depends on but does not build as read-only

<!-- K092 -->
- DO distinguish "does not exist" from "not in the loaded metadata"

<!-- K093 -->
- DO NOT certify a workload as sound from partial metadata, or report a component instance as missing because the
  solution that holds it was not loaded

<!-- K094 -->
- DO NOT hard-code a list of system entities or attributes

<!-- K243 -->
- DO load the transitive closure of a solution, each dependency once however many paths lead to it, and nothing else

<!-- K244 -->
- DO NOT evaluate project files or talk to a NuGet feed in the kernel. NuGet restore in the build resolves the nupkgs;
  the build integration reads the resolved graph, with the package version of each nupkg and its location in the
  NuGet cache, and hands it to the kernel

<!-- K246 -->
- DO accept a PD package as another entry point. It names the solutions it installs and their order

<!-- K252 -->
- DO report "does not exist" only when the dependency closure is complete for that question, and incomplete coverage
  otherwise

## How Dataverse does it

## Acceptance

<!-- K097 -->
Test: a solution that extends an entity from another vendor's solution nupkg and a system entity validates offline,
with every reference resolved.

<!-- K613 -->
- loading one solution loads its transitive dependencies, once each, from projects and from the NuGet cache

## Related
