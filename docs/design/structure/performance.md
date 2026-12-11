# Performance and portability

The budgets the kernel meets, and the runtimes it runs on, from .NET Framework to WebAssembly in a browser.

## Example

## How it works

<!-- K139 -->
The budgets are numbers in [roadmap.md](#budgets), checked by tests. A simple implementation that meets them
is enough.

<!-- K320 -->
| Property | Meaning |
|---|---|
| Indexed | By identity and by the relations queries follow: an entity's attributes, forms and views, an app module's component instances, everything a solution contains |

## Rules

<!-- K130 -->
- DO carry a change to one component instance through to the effective metadata, the diagnostics and the metadata API in
  well under one second on a large workspace

<!-- K131 -->
- DO load a typical solution cold in well under one second

<!-- K134 -->
- DO look up through an index, never a scan

<!-- K135 -->
- DO compile the core package for the browser, proven by continuous integration

<!-- K138 -->
- DO NOT leave the budgets for time and size until after a process host exists

<!-- K270 -->
- DO keep core safe for trimming and ahead-of-time compilation, and able to run in a browser: no reflection-based
  discovery or serialization, and no code generated at run time

<!-- K271 -->
- DO NOT use static mutable state. Registries and sets of validation rules are passed in

<!-- K272 -->
- DO perform once any expensive work that does not depend on the input, such as compiling XML schemas

<!-- K273 -->
- DO read and parse a file only once for each state of its content

<!-- K667 -->
### Budgets

The targets are checked by tests in continuous integration. A large workspace is 35 solutions and about 2,000
component instances.

<!-- K668 K670 -->
| What | Target |
|---|---|
| Cold load of a large workspace | under 1 s |
| One changed file, to the effective metadata and refreshed diagnostics | under 100 ms, never over 1 s |
| Lookup of a component instance by identity | constant time |
| Full validation of a large workspace, in a warm process | under 1 s |
| One workspace edit from a new process, written to disk | under 1 s |
| Comparison of two states of a large workspace | under 1 s |
| Cold load of a metadata snapshot of a typical solution (about 200 component instances) | under 100 ms |
| Dependencies of core | none |
| Size of core | a few hundred kilobytes |
| Browser build of core, the SolutionPackager format and the metadata API | trims with no warnings from this repository's code; under 3 MB compressed with the .NET runtime; ready in under 1 s |

## How Dataverse does it

## Acceptance

<!-- K654 -->
- the kernel answers the metadata API in a browser, within the budgets

## Related
