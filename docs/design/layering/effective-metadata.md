# Effective metadata

The result of merging every solution layer, which a runtime uses: how it is computed and kept current.

<!-- K314 -->
### Effective metadata

The effective metadata is the result of resolving every component instance stack: what an environment with these
solutions would report. Every consumer reads this result, and none combines copies of a component instance its own way.

## Example

## How it works

<!-- K053 -->
The kernel produces the effective metadata: what the solutions in a workspace amount to once layered, as an
environment would see them. Metadata sources feed the kernel; consumers read the effective metadata. Every change
yields a new metadata version and a metadata delta that describes what changed. The kernel keeps the content of each
solution beside the effective metadata, so that a change is written back to the solution it belongs to.

<!-- K315 K316 K318 -->
| Property | Meaning |
|---|---|
| For a resolution context | The deployed metadata is shared by everyone. A request names its resolution context, who is asking and in which app module, and gets the deployed metadata with the user layers that apply and without what that person may not see. The kernel computes the deployed metadata once; a resolution context adds only its own differences |
| Read-only | Changes go through operations on a solution |
| Explained | Every value can say which solution layer it comes from, and what lies beneath it |

## Rules

<!-- K124 -->
- DO compute effective metadata for a scope: everyone, a team, or one user in one app module

<!-- K148 -->
- DO NOT combine the copies of an entity from several solutions in a consumer because the kernel does not resolve
  them. Make the kernel resolve them

## How Dataverse does it

## Acceptance

## Related
