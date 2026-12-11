# Metadata sources

Where metadata comes from: source files, solution nupkgs, solution zips and live environments, and how they are
combined.

<!-- K235 -->
### Metadata sources

A metadata source supplies inputs and never decides what they mean.

## Example

## How it works

<!-- K236 -->
| Metadata source | Content |
|---|---|
| File set | A directory, a set of files in memory, or a directory overlaid with documents open and unsaved in an editor. A transactional file set buffers writes and discards them when one fails. Format packages read from file sets only |
| Solution nupkgs | Nupkgs in a NuGet cache, each carrying one solution zip |
| Metadata snapshot | Effective metadata saved earlier |

<!-- K237 -->
A live environment is a complete metadata source: a workload never kept in source control is loaded from it into a
workspace the same way as from source files, and can be written out as source files. A capture, the metadata loaded
from a live environment, records what it covers, and whether it holds the solution layers or only their effective
metadata. A live environment is also the metadata source for reference solution nupkgs of solutions that cannot be
obtained any other way, and the source files of a workload are compared with it to find drift.

## Rules

<!-- K098 -->
### 4. Pluggable metadata sources and formats

- DO keep the kernel unaware of where metadata came from: a folder, a solution zip, a solution nupkg, a live
  environment, a metadata snapshot or an edit made in memory

<!-- K100 -->
- DO treat a live environment as a complete metadata source: a workload never kept in source control loads from its
  environment into a workspace the same way and is written out in any format

<!-- K102 -->
- DO NOT reach for the network during a load. The caller names every input

<!-- K238 -->
- DO NOT trigger a NuGet restore, a download or an environment call from a load. The caller names every input

<!-- K239 -->
- DO NOT send any request when offline

## How Dataverse does it

<!-- K236 -->
| Metadata source | Content |
|---|---|
| Live environment | Metadata through the `RetrieveMetadataChanges` message, component instances as records by query, solutions and their component instances, and the component type definitions of configured component types. Refreshed incrementally with the `ServerVersionStamp` that this message returns |

## Acceptance

<!-- K076 -->
A metadata source that never had files, such as a live environment, produces the same workspace.

<!-- K104 -->
Test: load a solution from memory and write it to memory, with no disk. Load the same solution from an environment and
from its source files: the two workspaces agree on everything the source files state.

<!-- K605 -->
- a solution loads from memory and is written to memory

<!-- K618 -->
- a solution loaded from an environment and the same solution loaded from its source files agree on everything the
  source files state

## Related
