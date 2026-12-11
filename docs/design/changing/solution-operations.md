# Solution operations

Import, update, upgrade, patch, uninstall and export, as Dataverse performs them, and the state an environment keeps
between them.

## Example

## How it works

<!-- K300 -->
Upgrade and patch need the difference between two solution versions of the same solution. Uninstall needs the
dependency graph.

<!-- K302 -->
### Workspace and environment

Solutions reach the solution layers in two ways, and the solution layers are the same in both.

| Origin | Solution layers |
|---|---|
| Workspace | Declared: solutions and their order follow from projects, solution nupkgs and references, and the kernel computes the solution layers from them afresh |
| Environment | A history: solutions were installed, upgraded and removed one after another, and the solution layers are what that history left |

<!-- K303 -->
For an environment the kernel keeps the state that the next solution operation needs: for each installed solution its
solution version, its solution layers and the content it was installed from. With this state, an import processes only
the component instances that changed since the last import, as Dataverse does; an upgrade knows what to remove; an
uninstall restores what lies beneath. The state is a value that can be saved and loaded, and the process host stores
it.

<!-- K304 -->
The metadata of an environment changes only through solution operations, which is what makes deployed metadata
enforced ([user layers](../layering/user-layers.md#user-layers)).

## Rules

<!-- K301 -->
- DO refuse, with a diagnostic, an operation the kernel cannot reproduce faithfully
- DO NOT approximate an operation

## How Dataverse does it

<!-- K299 -->
### Solution operations

| Operation | Effect on the solution layers |
|---|---|
| Install | Adds a solution layer for every component instance of the solution, above what is installed |
| Update | Replaces the solution layers of the solution with those of the new solution version. Component instances that the new solution version lacks stay |
| Upgrade | As update, then removes the component instances that the new solution version no longer contains. Stage for upgrade holds the new solution version beside the old one until the upgrade is applied |
| Patch | Adds or updates component instances of its parent solution. Removes nothing |
| Uninstall | Removes the solution layers of the solution. Component instances left with no solution layer are deleted; the rest resolve again from the solution layers that remain. Refused while a component instance outside the solution depends on one of its component instances |
| Removing unmanaged changes | Drops the unmanaged layer of one component instance, so the managed layers show through |

<!-- K389 -->
- which component types an upgrade compares when it skips unchanged component instances

<!-- K471 K473 K515 K516 K517 K518 K519 K520 K521 K522 K523 K524 K525 K526 K527 K528 K529 K530 -->
| Id | Behavior | Evidence |
|---|---|---|
| L11 | Uninstalling a managed solution brings the solution layer beneath into effect | [solution layers] |
| L13 | A component instance has a state, its `componentstate`: published, unpublished, deleted | Entity reference, `componentstate` |
| O01 | Importing a managed solution adds its managed layer | [solution layers] |
| O02 | Update: the newer solution replaces the installed one. Component instances the newer solution lacks stay | [update] |
| O03 | Upgrade: as update, and component instances the newer solution lacks are deleted. Patches are rolled up | [update] |
| O04 | Stage for upgrade: the newer solution is installed beside the older one, named with the suffix `_Upgrade`. Applying the upgrade deletes the older solution and its patches | [update], [patches] |
| O05 | A newer solution has a higher solution version | [update] |
| O06 | A patch needs its parent solution, the major and minor numbers of the parent's solution version and a higher build or revision number. A patch adds and changes, and removes nothing | [patches] |
| O07 | Deleting a parent solution deletes its patches, in one transaction | [patches] |
| O08 | Overwriting customizations on import removes unmanaged changes to the solution's top-wins component instances | [update] |
| O09 | Removing the unmanaged layer of a component instance is refused when it is the only solution layer | [solution layer view] |
| O10 | Managed component instances arrive published. Unmanaged changes to publishable component instances take effect on publish | [update], [dependencies] |
| O11 | Uninstalling a solution deletes its component instances, and is refused while something depends on them | [update], [dependencies] |
| O12 | A root component is included with all its subcomponents, with selected subcomponents, or as a shell | Entity reference, `rootcomponentbehavior` |
| O13 | An import processes the component instances present in the solution, subcomponents included, and leaves the others as they are | Assumed |
| O14 | An import runs in one transaction. A failure leaves nothing behind | Assumed |
| O15 | An upgrade compares the newer solution with the previous one, which the environment keeps, and processes only the component instances that changed. It does not do so when overwriting customizations is asked for, or when the previous solution zip is missing | Assumed |
| O16 | Which component types that comparison covers | |

<!-- B277 -->
| Area | Behavior |
|---|---|
| Solution import | The solution version must be higher than that of the installed solution; unique names of solutions match without regard to case |

<!-- K545 -->
| Cited as | Page |
|---|---|
| [solution layers] | Solution layers, application lifecycle management guide |
| [solution layer view] | Solution layers, maker guide: viewing solution layers, removing the unmanaged layer |
| [update] | Upgrade or update a solution |
| [patches] | Create patches to simplify solution updates |
| [dependencies] | Dependency tracking, application lifecycle management guide |

<!-- K546 -->
[solution layers]: https://learn.microsoft.com/power-platform/alm/solution-layers-alm
[solution layer view]: https://learn.microsoft.com/power-apps/maker/data-platform/solution-layers
[update]: https://learn.microsoft.com/power-apps/maker/data-platform/update-solutions
[patches]: https://learn.microsoft.com/power-platform/alm/create-patches-simplify-solution-updates
[dependencies]: https://learn.microsoft.com/power-platform/alm/dependency-tracking-solution-components

## Acceptance

<!-- K631 -->
- a change to one component instance reaches a development environment as an import of that component instance alone

<!-- K646 -->
- each operation leaves the same effective metadata as the same operation in an environment, for the fixtures

<!-- K647 -->
- the kernel refuses a deployment that an environment would refuse, for the same cause, before it is tried on an
  environment

## Related
