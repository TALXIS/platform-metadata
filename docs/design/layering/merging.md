# Merging

How the solution layers of one component instance combine: the top solution layer wins, or the changes of every
solution layer are merged.

## Example

## How it works

<!-- K288 -->
### Resolution

| Layer merge behavior | Applies to | Meaning |
|---|---|---|
| Top wins | Most component types | The effective component instance is the one in the topmost solution layer that has it |
| Merged | The component types Dataverse merges: forms, sitemaps, app modules, ribbons | The solution layers are combined |
| Combined options | Option sets | Every option a managed solution defines is available; uninstalling a solution returns the options to what they were |
| By kind of role | Security roles | A custom role is replaced, a predefined role is merged |
| By language | Labels | [Labels](../metadata/labels.md#labels) |

## Rules

<!-- K181 -->
- DO select the code that merges the solution layers of a component instance by its component type

## How Dataverse does it

<!-- K388 -->
- how the ribbon differences of several solution layers combine

<!-- K468 K474 K475 K476 K477 K478 K507 K543 -->
| Id | Behavior | Evidence |
|---|---|---|
| L08 | For a top-wins component type the top solution layer decides | [solution layers] |
| R01 | Forms, sitemaps and app modules are merged | [solution layers] |
| R02 | Ribbon customizations are merged. How is not documented | [update]; [solution layers] names only the component types of R01 |
| R03 | The options of an option set from all managed layers are available. Uninstalling a solution restores the options as they were | [merge] |
| R04 | A custom security role is replaced by an import | [merge] |
| R05 | A predefined security role is merged: manually added privileges are removed, changed privilege levels are kept | [merge] |
| M26 | Overwriting customizations on import does not apply to merged component types | [merge], [update] |
| T03 | A configured component type is top wins | Assumed |

<!-- K545 -->
| Cited as | Page |
|---|---|
| [solution layers] | Solution layers, application lifecycle management guide |
| [merge] | Understand how managed solutions are merged |
| [update] | Upgrade or update a solution |

<!-- K546 -->
[solution layers]: https://learn.microsoft.com/power-platform/alm/solution-layers-alm
[merge]: https://learn.microsoft.com/power-platform/alm/how-managed-solutions-merged
[update]: https://learn.microsoft.com/power-apps/maker/data-platform/update-solutions

## Acceptance

<!-- K616 -->
- the effective entity has the attributes of every solution that adds one

## Related
