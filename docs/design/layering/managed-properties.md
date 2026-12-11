# Managed properties

Which customizations a managed solution allows on its component instances, and how the kernel enforces them.

## Example

## How it works

## Rules

## How Dataverse does it

<!-- K298 -->
### Managed properties

A component instance in a managed solution states, through its managed properties, which of its properties a
solution layer above it may change. The kernel reads managed properties with the component instance and applies them
when it composes a solution layer over a managed layer. A change that the managed properties forbid has the effect it
has in Dataverse, and the kernel reports it.

<!-- K511 K512 K513 K514 -->
| Id | Behavior | Evidence |
|---|---|---|
| P01 | A managed component instance states what may be customized above it. With customization off, nothing may | [properties] |
| P02 | An entity has more managed properties: display name, new forms, new charts, new views, hierarchical relationship, change tracking, search, other properties | [properties] |
| P03 | Managed properties take effect in a managed layer and change only by an update from the publisher of the solution | [properties] |
| P04 | An unmanaged change to a component instance that is not customizable is left out without an error. For a component instance of a configured component type from another publisher it is refused | Assumed |

<!-- K545 -->
| Cited as | Page |
|---|---|
| [properties] | Managed properties |

<!-- K546 -->
[properties]: https://learn.microsoft.com/power-platform/alm/managed-properties-alm

## Acceptance

<!-- K650 -->
- a change that managed properties forbid is reported

## Related
