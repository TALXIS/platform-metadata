# Writing back

How a change in memory becomes files on disk: only what changed, all or nothing, with no noise in the diff.

## Example

## How it works

## Rules

<!-- K079 -->
- DO write an unchanged solution back byte for byte; after a change, touch only the files the change requires

<!-- K086 -->
- DO NOT force a change to a solution's source files by an update of these libraries

<!-- K229 -->
- DO write only what changed. The workspace tells a writer which component instances changed

<!-- K230 -->
- DO write the files of one workspace edit through a transactional file set, so that a failure leaves no half-written
  solution

<!-- K355 -->
- DO touch only the files the change requires

<!-- K356 -->
- DO refuse a write when a file changed in its file set since the kernel read it

<!-- K357 -->
- DO require the caller to name the solution to write when a workspace holds several

<!-- K358 -->
- DO write a solution from its own contributions, never from the effective metadata

## How Dataverse does it

## Acceptance

<!-- K607 -->
- a component instance created in memory is written, and a changed one touches only its own files

<!-- K608 -->
- an unchanged solution is written back without a changed byte

## Related
