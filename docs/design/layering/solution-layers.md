# Solution layers

How the solutions in an environment stack up for each component instance, managed and unmanaged, as Dataverse stacks
them.

## Example

## How it works

<!-- K281 -->
The kind, managed or unmanaged, says how a solution layer was imported. Whose solution layer it is has names of its
own, seen from the environment owner:

| Name | Whose | Kind |
|---|---|---|
| System layer | The runtime's own | Managed |
| Vendor layer | A first-party product of Microsoft, such as Dynamics 365 Sales, or the product of an independent software vendor | Managed |
| Customer layer | A workload of the environment owner | Managed where installed, unmanaged where developed |
| User layer | One user or one team, above the solution layers ([user layers](user-layers.md#user-layers)) | Data, not a solution |

<!-- K282 -->
In a workspace the order of the solution layers comes from what would decide it in an environment:

- a solution installs after the solutions it depends on
- a PD package states the order of the solutions it installs
- an environment used as a metadata source has recorded the order it used

<!-- K285 -->
The same solution is unmanaged where it is developed and managed where it is installed. Both projections come from the
same contributions.

<!-- K286 -->
| Projection | Solution layers |
|---|---|
| As developed | Reference solutions are managed layers. The solutions being built share the unmanaged layer, and each solution project holds its own copy of its component instances. The kernel reports copies of one component instance that disagree, because an environment would hold only one |
| As installed | Every solution is a managed layer, in import order |

## Rules

<!-- K087 -->
- DO NOT approximate layering, present a precedence rule of the kernel as Dataverse's, or add diff noise to a
  solution's repository

<!-- K095 -->
- DO NOT leave the choice of solutions and the order of their solution layers to each consumer. A test may state them
  explicitly

<!-- K283 -->
Where none of these fixes the order of two solutions and the effective metadata depends on that order, the kernel
reports this and does not pick an order.

## How Dataverse does it

<!-- K279 -->
### Solution layers

The kernel reproduces how Dataverse stacks solution layers
([solution layers](https://learn.microsoft.com/power-platform/alm/solution-layers-alm),
[how managed solutions are merged](https://learn.microsoft.com/power-platform/alm/how-managed-solutions-merged)).

<!-- K280 -->
### Kinds and order

| Position | Solution layer | Content |
|---|---|---|
| Bottom | System layer | What Dataverse itself defines |
| Middle | Managed layers | One for each managed solution, in the order the solutions were installed |
| Top | Unmanaged layer | One unmanaged layer, shared by every unmanaged solution |

<!-- K284 -->
In Dataverse, install order is not the only input to the order of solution layers. The import message can ask for a
position (`LayerDesiredOrder`), and the solution layer of a patch or a holding solution sits next to that of its parent
solution. Other inputs are listed under [open questions](#how-dataverse-does-it).

<!-- K287 -->
### Component instance stacks

Layering is per component instance, at Dataverse's granularity: an entity, each of its attributes, relationships and
alternate keys, and each of its forms and views have stacks of solution layers of their own. A solution can include an
entity without its attributes, or with only some of them, so the kernel assembles the effective entity: entity-level
properties from the entity's stack, and every attribute, relationship, alternate key, form and view from its own stack.
A partial entity in an upper solution layer never removes what a lower solution layer defined.

<!-- K387 -->
- whether the position of a managed layer depends on its publisher

<!-- K461 K462 K463 K464 K465 K466 K467 K469 K470 K472 -->
| Id | Behavior | Evidence |
|---|---|---|
| L01 | A component instance has a stack of solution layers: the system layer at the base, managed layers above it, one unmanaged layer on top | [solution layers] |
| L02 | A managed solution installed later sits above those installed before | [solution layers] |
| L03 | A patch sits with its parent solution, below solutions installed after the parent | [patches] |
| L04 | A pending upgrade sits above the base solution and its patches | [solution layers] |
| L05 | An update keeps the solution layer of the solution where it is | Assumed |
| L06 | An import may ask for the place of its managed layer among the others | Assumed |
| L07 | Whether the publisher of a solution affects the place of its managed layer | |
| L09 | All unmanaged solutions share one unmanaged layer | [solution layers] |
| L10 | Solution layers exist for each component instance: the attributes, forms, views and relationships of an entity have solution layers of their own | [solution layers] |
| L12 | A solution layer records the properties it changed, apart from all properties of the component instance | [solution layer view] |

<!-- K767 -->
Use `ImportManagedLayer(...)` for managed solution imports and `ImportActiveLayerSnapshot(...)` for unmanaged source
projects. Avoid treating every unmanaged solution as a separate solution layer; unmanaged projects share the Dataverse
Active layer.

<!-- B284 -->
| Area | Behavior |
|---|---|
| Solution-aware entities | One database row for each solution layer of a component instance, identified by the component instance id and the solution, with a `componentstate` and an `overwritetime`. The database row in effect is the top one that is not deleted |

<!-- K545 -->
| Cited as | Page |
|---|---|
| [solution layers] | Solution layers, application lifecycle management guide |
| [solution layer view] | Solution layers, maker guide: viewing solution layers, removing the unmanaged layer |
| [patches] | Create patches to simplify solution updates |

<!-- K546 -->
[solution layers]: https://learn.microsoft.com/power-platform/alm/solution-layers-alm
[solution layer view]: https://learn.microsoft.com/power-apps/maker/data-platform/solution-layers
[patches]: https://learn.microsoft.com/power-platform/alm/create-patches-simplify-solution-updates

## Acceptance

## Related
