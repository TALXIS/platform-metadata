# Metadata versions

How the kernel tells two states of metadata apart: metadata versions, metadata deltas and the change feed.

<!-- K330 -->
### Changes

A change is anything that alters a contribution: an edited file, a document changed in an editor, a workspace edit, a
solution installed or removed, a refreshed capture. It produces a new metadata version and a metadata delta: the
component instances added, changed or removed, and for a changed component instance what changed in it. The kernel
resolves again only the stacks the change touches, rebuilds only the dependency graph edges of those
component instances, and runs again only the validation rules that read them.

## Example

## How it works

<!-- K277 -->
A change produces metadata version N+1 and a metadata delta, and the kernel recomputes only what depends on the change.

<!-- K317 -->
| Property | Meaning |
|---|---|
| Versioned | A reader sees one metadata version, never a mixture of two. A metadata version is cheap to keep while someone still reads it |

<!-- K331 -->
Metadata deltas make up the kernel's change feed.

| Consumer | Turns the metadata delta into |
|---|---|
| Language server | Refreshed diagnostics |
| Metadata API | A new metadata version stamp and the answer to "what changed since" |
| Data service | Database schema changes |

<!-- K338 -->
### State comparison

Anything that resolves to effective metadata can be compared with anything else that does: the working tree of a
workspace, a commit, one package version of a solution nupkg, an environment, a metadata snapshot. The result is a
metadata delta in component instances and their component elements, not lines of text.

<!-- K341 -->
| Use | States compared |
|---|---|
| Review | The base and the head of a pull request |
| Drift | The source files and an environment |
| Upgrade preview | The installed solution version of a solution and the next one |
| Delta delivery | The state to deliver and the state of the target environment |

<!-- K342 -->
An import costs time in proportion to the size of the solution. A development environment needs only what changed.

## Rules

<!-- K132 -->
- DO publish each state of the effective metadata as a metadata version and report what changed since a given
  metadata version

<!-- K133 -->
- DO recompute only what a change affected

<!-- K137 -->
- DO NOT make a full reload from disk the only way to see a change

<!-- K333 -->
- DO publish whole metadata versions only. An edit that spans several files, a workspace edit or a Git branch switch
  produces one metadata version

<!-- K334 -->
- DO show a reader one metadata version, never a mixture of two

<!-- K335 -->
- DO keep the last readable state of a component instance whose source file became unreadable, and report the
  diagnostic

<!-- K336 -->
- DO NOT publish a metadata version for a change that leaves the metadata equal, such as a rewritten file with the same
  content

<!-- K339 -->
- DO give every component instance a content hash of its metadata, independent of the format it was read from, so that
  equal component instances are found without a structural comparison

<!-- K340 -->
- DO compare states from different metadata sources: a commit with an environment, one package version of a
  solution nupkg with a working tree

<!-- K343 -->
- DO produce, from a metadata delta, a solution that holds only the changed component instances, in the shape Dataverse
  accepts for an update, with the list of component instances to delete and the list to publish

<!-- K344 -->
- DO record what was delivered to each environment, so that the next comparison needs no capture

<!-- K345 -->
- DO compare that record with the environment before a delivery and report drift

<!-- K346 -->
- CONSIDER delta delivery for development environments only. A release ships whole solution versions

<!-- K347 -->
- CONSIDER changing metadata in a development environment directly through its API where an import is too slow

## How Dataverse does it

<!-- K332 -->
The change feed follows Dataverse's metadata change tracking, the `RetrieveMetadataChanges` message: a calling program
presents the metadata version stamp it has and receives what was added or changed and the ids of what was deleted. A
program written against Dataverse's metadata refresh works unchanged.

<!-- K348 -->
- DO state how Dataverse treats a partial solution as a row of [conformance.md](#how-dataverse-does-it) before delta delivery
  depends on it, and record a fixture for it

## Acceptance

<!-- K337 -->
Test: after any sequence of changes that leaves every source file readable, the state the kernel built incrementally
equals the state of a fresh load of the final source files. A source file that became unreadable keeps its last
readable state, which a fresh load cannot have; that case has a test of its own.

<!-- K628 -->
- after any sequence of edits that leaves every file readable, the state the kernel built incrementally equals the state
  of a fresh load of the final files

<!-- K629 -->
- a workspace edit that writes several files produces one metadata version

<!-- K630 -->
- after a file becomes unreadable, the kernel keeps the previous state in place and reports a diagnostic

<!-- K653 -->
- a consumer of the change feed can derive every database schema change between two metadata versions

## Related
