# Dataverse conformance

Where the kernel stands against Dataverse's behavior, one behavior to a row.

This document and [gaps.md](gaps.md) describe the code as it is. Every other document describes the design.

## Rules

- DO change a row in the pull request that changes what the row says
- DO add a row before writing code for a behavior that has none
- DO give every row a source: Microsoft's documentation, a fixture recorded from an environment, or the design where
  the kernel decides
- DO NOT state how Dataverse behaves without a source. Such a row is open until a fixture answers it
  ([open questions](runtime-architecture.md#open-questions))
- DO NOT mark a row proven on a test written by hand. A proven row names its fixture
- DO refer to a row by its identifier in issues, pull requests and tests. An identifier is not reused

## States

| State | Meaning |
|---|---|
| Proven | A fixture recorded from an environment passes |
| Built | Code and hand-written tests exist |
| Differs | The code does something other than the source says |
| Absent | No code |
| Open | The behavior is not established |

Layer stacks are built when a workspace loads, and nothing reads the resolved result. Validation, the writer and the
component lists of the workspace use the copy loaded last ([gaps](gaps.md#2-whole-system-workspace)). A row marked
built below says the mechanism exists, not that a consumer gets its result.

## Layers

| Id | Behavior | Source | State | Code |
|---|---|---|---|---|
| L01 | A component has a stack of layers: the system layer at the base, managed layers above it, one unmanaged layer on top | [layers] | Built | `LayerStack` orders by kind, then by a number |
| L02 | A managed solution installed later sits above those installed before | [layers] | Built | The caller passes the order as a number |
| L03 | A patch sits with its parent, below solutions installed after the parent | [patches] | Absent | No notion of a patch |
| L04 | A pending upgrade sits above the base and its patches | [layers] | Absent | No notion of a pending upgrade |
| L05 | Other inputs to the position of a managed layer | fixture | Open | |
| L06 | For a top-wins type the top layer decides | [layers] | Built | `LayerStack.ResolveTopWins` |
| L07 | All unmanaged solutions share one unmanaged layer | [layers] | Built | Each unmanaged project is a snapshot of that layer; the highest order wins |
| L08 | Layers exist for each component: the columns, forms, views and relationships of a table layer on their own | [layers] | Differs | A table is one unit. A table present in two solutions is not combined |
| L09 | Uninstalling a managed solution brings the layer beneath into effect | [layers] | Built | `RemoveSolutionLayers`, in memory, with no dependency check |
| L10 | A layer records the properties it changed, apart from all properties of the component | [layer view] | Absent | A layer holds a whole component or a difference tree |
| L11 | A component has a state: published, unpublished, deleted | table reference, `componentstate` | Absent | `ComponentState` exists. No reader sets it |

## Resolution by component type

| Id | Behavior | Source | State | Code |
|---|---|---|---|---|
| R01 | Forms, sitemaps and model-driven apps are merged. Other types are top wins | [layers] | Built | `FormMerger`, `SiteMapMerger`, `AppModuleMerger` |
| R02 | Ribbon customizations are merged. How is not documented | [update]; [layers] names only the types of R01 | Open | `RibbonMerger` merges differences |
| R03 | The options of a choice from all managed layers are available. Uninstalling a solution restores the options as they were | [merge] | Differs | A choice is top wins |
| R04 | A custom security role is replaced by an import | [merge] | Built | Top wins |
| R05 | A predefined security role is merged: manually added privileges are removed, changed privilege levels are kept | [merge] | Absent | Every role is top wins |
| R06 | Each label has its own layers | [layer view] | Absent | Labels travel with their component |
| R07 | Labels across layers and languages ([behavior notes](runtime-architecture.md#labels)) | fixture | Open | |

## Form and sitemap differences

| Id | Behavior | Source | State | Code |
|---|---|---|---|---|
| M01 | A managed solution holds only the differences of a form. Installing merges them into the form beneath | [merge] | Built | `TreeMergeEngine` applies added, modified and removed nodes |
| M02 | A mark applies to the node it identifies and to no other | [design](runtime-architecture.md#solution-actions) | Differs | A single sibling of the same name is matched without comparing keys. A target whose identifier matches nothing falls back to name, ordinal and position: removing an unknown tab removes the only tab |
| M03 | A label is matched by its language | [design](architecture.md#parts) | Differs | Matched by position. Changing the label of one language overwrites another |
| M04 | A GUID identifier matches whatever its case and braces | [design](architecture.md#model) | Differs | Compared as text. A miss then falls on the first sibling |
| M05 | An identifier that is not a GUID: with or without case | fixture | Open | Compared as text |
| M06 | Ordinals belong to the difference, not to the merged component | [design](runtime-architecture.md#solution-actions) | Differs | `ordinalvalue` stays on the merged node |
| M07 | The place of a node among its siblings | fixture | Open | Children with an ordinal sort before all children without one. A section added at ordinal 1 lands before the existing section |
| M08 | A modified node and the attributes it does not carry | fixture | Open | Attributes absent from the difference are removed |
| M09 | A node added by two layers | fixture | Open | It appears twice |
| M10 | A node moved to another parent | fixture | Open | Not modeled |
| M11 | The form in the unmanaged layer is the form in effect | [merge] | Differs | Every layer above the lowest is read as a difference. A whole form without marks changes nothing |
| M12 | An exported difference holds only what changed | [merge] | Differs | `ComputeDiff` reports an unchanged label as added and removed, and one added row as two added and one removed |
| M13 | Form merge is section by section. An unmanaged change to a section conceals managed changes to that section | [merge] | Absent | |
| M14 | Parts that cannot be merged go to a conflicts tab | [merge] | Absent | |
| M15 | When the conflicts tab is created | fixture | Open | |
| M16 | Uninstalling a managed solution removes only the form elements it brought | [merge] | Built | Follows from merging the layers that remain. No test with a form |
| M17 | Overwriting customizations on import does not apply to merged types | [merge], [update] | Absent | No import options |
| M18 | The new forms of a table are interleaved with the existing ones in its list of forms | [merge] | Absent | The order of forms is not modeled |
| M19 | Sitemap differences hold changed, moved, added and removed items | [merge] | Built | `SiteMapMerger` on the same engine. Moves are M10 |
| M20 | A new sitemap element goes to the bottom of its container | [merge] | Built | An added node without an ordinal is appended |
| M21 | An unmanaged import of a form: whole form or difference | fixture | Open | |

## Managed properties

| Id | Behavior | Source | State | Code |
|---|---|---|---|---|
| P01 | A managed component states what may be customized above it. With customization off, nothing may | [properties] | Absent | `IsCustomizable` is read for some component types and written back. Nothing applies it |
| P02 | A table states more: display name, new forms, new charts, new views, hierarchical relationship, change tracking, search, other properties | [properties] | Absent | Not in the model |
| P03 | Managed properties take effect in a managed layer and change only by an update from the publisher | [properties] | Absent | |
| P04 | A change they forbid: refused or left out | fixture | Open | |

## Solution operations

| Id | Behavior | Source | State | Code |
|---|---|---|---|---|
| O01 | Importing a managed solution adds its layer | [layers] | Built | `ImportManagedLayer`, in memory |
| O02 | Update: the solution is replaced by the new version. Components the new version lacks stay | [update] | Differs | A second import of a solution adds a second layer |
| O03 | Upgrade: as update, and components the new version lacks are deleted. Patches are rolled up | [update] | Absent | |
| O04 | Stage for upgrade: the new version is installed beside the old one, named with the suffix `_Upgrade`. Applying it deletes the old version and its patches | [update], [patches] | Absent | |
| O05 | A new version has a higher version number | [update] | Absent | |
| O06 | A patch needs its parent, the parent's major and minor version and a higher build or revision. It adds and changes, and removes nothing | [patches] | Absent | |
| O07 | Deleting a parent solution deletes its patches, in one transaction | [patches] | Absent | |
| O08 | Overwriting customizations on import removes unmanaged changes to the solution's top-wins components | [update] | Absent | |
| O09 | Removing the unmanaged layer of a component, refused when it is the only layer | [layer view] | Absent | |
| O10 | Managed components arrive published. Unmanaged changes to publishable components take effect on publish | [update] | Absent | L11 |
| O11 | Uninstalling deletes the components of a solution, refused while something depends on them | [update], [dependencies] | Differs | Layers are removed with no check |
| O12 | A root component is included with all its parts, with selected parts, or as a shell | table reference, `rootcomponentbehavior` | Built | Read from the manifest and used when writing. No effect on layers |
| O13 | Which components an import skips as unchanged | fixture | Open | |

## Dependencies

| Id | Behavior | Source | State | Code |
|---|---|---|---|---|
| D01 | Dependencies between components are tracked, of three kinds: internal, published, unpublished | [dependencies] | Absent | No dependency in the model |
| D02 | A component cannot be deleted while another depends on it | [dependencies] | Absent | |
| D03 | Export lists the components a solution needs and does not contain | [dependencies] | Absent | A new manifest gets an empty `MissingDependencies` |
| D04 | Import fails when a required component is neither in the solution nor in the target | [dependencies] | Absent | |
| D05 | A managed component depends only on managed components | [dependencies] | Absent | |
| D06 | A patch depends on its parent solution | [patches] | Absent | |
| D07 | A form depends on the columns it shows, on the relationships of its lookups, on the views of its subgrids and on its script libraries | [dependencies] | Absent | No reference is extracted. A control bound to a column that does not exist passes validation |
| D08 | A column of a global choice depends on the choice | [dependencies] | Absent | |
| D09 | A ribbon and a sitemap depend on web resources named through `$webresource:` | [dependencies] | Absent | |
| D10 | A plug-in step depends on its assembly. A workflow depends on its table and on what it references | [dependencies] | Absent | |

## Component types

| Id | Behavior | Source | State | Code |
|---|---|---|---|---|
| T01 | Component types are the values of the `componenttype` choice | [dependencies] | Built | `ComponentType` lists the codes. Some have a definition, fewer a typed model |
| T02 | Types declared by solution metadata, with a code that differs between environments ([behavior notes](runtime-architecture.md#declared-component-types)) | fixture | Open | Files of such types pass validation and are written back as text. No definition is read |

## Sources

| Key | Page |
|---|---|
| [layers] | Solution layers, application lifecycle guide |
| [layer view] | Solution layers, maker guide: viewing layers, removing the unmanaged layer |
| [merge] | Understand how managed solutions are merged |
| [update] | Upgrade or update a solution |
| [patches] | Create patches to simplify solution updates |
| [properties] | Managed properties |
| [dependencies] | Dependency tracking for solution components |

[layers]: https://learn.microsoft.com/power-platform/alm/solution-layers-alm
[layer view]: https://learn.microsoft.com/power-apps/maker/data-platform/solution-layers
[merge]: https://learn.microsoft.com/power-platform/alm/how-managed-solutions-merged
[update]: https://learn.microsoft.com/power-apps/maker/data-platform/update-solutions
[patches]: https://learn.microsoft.com/power-platform/alm/create-patches-simplify-solution-updates
[properties]: https://learn.microsoft.com/power-platform/alm/managed-properties-alm
[dependencies]: https://learn.microsoft.com/power-platform/alm/dependency-tracking-solution-components
