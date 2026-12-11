# Language server

How an editor or an agent learns what is wrong within a second of a change, and which fixes it can apply.

<!-- K360 -->
### Language features

A language server gives an editor or a coding agent feedback while files change, and a way to change the workspace
without knowing its file layout. It is the first process host that runs the whole path from a change to its
consequences, and it keeps that path within its budget.

## Example

## How it works

<!-- K361 -->
| Feature | Behavior |
|---|---|
| Documents | Open documents overlay the file set, saved or not. Every edit is a change |
| Diagnostics | Arrive for the edited file and for every file whose diagnostics depend on it: renaming an attribute of an entity reports the forms and views that still use the old name |
| Completion | Where a reference is expected: entities, attributes, relationships, option sets and their values, forms and views, kinds of control |
| Navigation | From a reference to what it names and from a component instance to everything that uses it, across solutions and into reference solutions |
| Hover | The effective value and the solution layer it comes from |
| Workspace edits | Offered where they apply; return text edits for the editor to apply |
| Rename | Follows the dependency graph |

## Rules

## How Dataverse does it

## Acceptance

<!-- K623 -->
- an edit to a file, saved or not, refreshes its diagnostics and those of every file that depends on it within the
  budget

<!-- K625 -->
- completion offers the entities and attributes of the whole workspace, dependencies included

<!-- K627 -->
- a coding agent gets the same diagnostics after each edit that an editor does

## Related
