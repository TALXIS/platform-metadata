# Nupkgs

How the code of the kernel is split into nupkgs, and what each nupkg may know and depend on.

## Example

## How it works

<!-- K106 -->
| Belongs to | Content |
|---|---|
| The core package | Concepts of the solution framework: solutions, publishers, managed and unmanaged layers, component types, dependencies |
| A runtime profile | Component type codes, system entities and attributes, a base language, how an environment stores things |

<!-- K167 -->
### Structure

From the top down:

| Tier | Holds |
|---|---|
| Process hosts | The command line, the build SDK, editors, servers. They live in other repositories |
| API packages | Language features, the metadata API, solution messages, the workload contract. No process, no transport |
| Generators | Generators of typed C# and TypeScript code |
| Validation rules | Checks over the workspace and the effective metadata |
| Metadata sources | File sets, solution nupkgs, a live environment |
| Formats | Format packages: the SolutionPackager folder, the solution zip, others |
| Runtime profiles | Dataverse: component type codes, system entities and attributes, a base language |
| Core | Component types, component instances, solutions, solution layers, dependencies, effective metadata, metadata deltas, workspace edits, diagnostics |

## Rules

<!-- K005 -->
- Small: the core package depends on no other nupkg

<!-- K017 -->
Add only the nupkgs you need. The core package depends on no Dataverse SDK, no HTTP or SQL library and no nupkg of
the backend.

<!-- K019 -->
The nupkgs target `netstandard2.0`. The core package and `TALXIS.Platform.Metadata.Query` also target `net462` for the
Dataverse plug-in sandbox. `TALXIS.Platform.Metadata.Packaging` targets `net10.0`.

<!-- K042 -->
### No external dependencies
The core package must depend only on `System.*` namespaces. No Dataverse SDK, no HTTP clients, no database drivers.
Consumers bring their own I/O.

<!-- K043 -->
### netstandard2.0
Every nupkg of the kernel except `TALXIS.Platform.Metadata.Packaging` targets netstandard2.0, so that MSBuild tasks,
template scripts, the command line and the backend can all load it. The core package and
`TALXIS.Platform.Metadata.Query` also target net462. `TALXIS.Platform.Metadata.Packaging` targets net10.0.

<!-- K101 -->
- DO NOT use file paths or file access in the core package

<!-- K103 -->
- DO NOT expose a public API whose only input is a directory path, or derive the identity of a component instance
  from a file path

<!-- K136 -->
- DO NOT give the core package a nupkg dependency, reflection-based discovery or serialization, code generated at run
  time or static mutable state

<!-- K141 -->
- DO make a nupkg depend only on what it needs, and keep validation rules about a neighboring concern with that
  concern

<!-- K145 -->
- DO NOT make the kernel aware of templates, commands, MSBuild, HTTP, a transport or a particular front end

<!-- K168 -->
A tier depends only on the tiers below it. Core depends on nothing.

<!-- K169 -->
| Tier | Knows the runtime | Knows a format | May touch files or the network |
|---|---|---|---|
| Core | no | no | no |
| A runtime profile | its own | no | no |
| A format package | its runtime's | its own | only through a file set |
| A source package | only where its metadata source requires it | no | yes, when the caller asks |
| Validation rules | only validation rules that live in a runtime profile | no | no |
| API packages | The metadata API and the solution messages use Dataverse's shapes. Language features and the workload contract are neutral | no | no |
| A generator | the SDK its output targets | no | no; it returns text |

<!-- K171 -->
- DO NOT use a component type code, a system attribute, a path, a file name or a folder layout outside the runtime
  profile or the format package that owns it

<!-- K261 -->
- DO NOT put code that loads validation rules in core. It lives in its own nupkg

<!-- K268 -->
- DO target core at the lowest common denominator its consumers need, including build tasks and plug-in sandboxes

<!-- K269 -->
- DO NOT give core a dependency

<!-- K278 -->
Nothing after the format packages reads files, and no step knows which steps read its output.

## How Dataverse does it

## Acceptance

<!-- K609 -->
- no component type code, path or Dataverse fact appears outside the runtime profile and the format packages

## Related
