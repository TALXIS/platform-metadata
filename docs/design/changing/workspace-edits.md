# Workspace edits

How a person, a template or an agent changes a workload: one named edit, applied and checked in memory before any file
is written.

<!-- K349 -->
### Workspace edits and writing back

A workspace edit is a named change to a workspace: create an entity, add an attribute, place a control on a form, add
an entity to an app module. It is the same whether invoked from a library call, a command of the command line or a
language server.

## Example

## How it works

## Rules

<!-- K350 -->
- DO describe a workspace edit as data: the component types it applies to, its parameters and what it produces. A
  command line or an editor then lists the workspace edits for each component type without code written for that
  component type, and configured component types get the generic workspace edits

<!-- K351 -->
- DO aim a workspace edit at one solution being built in the workspace, never at a reference solution

<!-- K352 -->
- DO extend an inherited component instance the way Dataverse exports it from an unmanaged solution: an entity another
  solution owns appears in the target solution as a shell with only the target solution's own attributes, and a
  changed form appears in full

<!-- K353 -->
- DO NOT copy the effective component instance into the target solution

<!-- K354 -->
- DO apply a workspace edit to the metadata and validate the result in the same workspace before writing

## How Dataverse does it

## Acceptance

<!-- K626 -->
- a workspace edit offered by the server changes the workspace and returns text edits that touch only the files it
  must

<!-- K636 -->
2. it creates a solution with an entity, attributes, a relationship, a form, a view, an app module with a sitemap
   entry, a security role and a plug-in step, each as a workspace edit, in one process

## Related
