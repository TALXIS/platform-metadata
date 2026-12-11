# Dataverse conformance

This document lists Dataverse's behavior, one behavior to a row, and where the kernel stands on each.

This document and [gaps.md](gaps.md) say where the code stands. The design documents do not state the status of the
code.

## Rules

- DO change a row in the pull request whose change makes the row out of date
- DO add a row before writing code for a behavior that has none
- DO give every row its evidence. An open row says what is not known and has no evidence
- DO state a behavior that the documentation does not cover, as observed or as assumed, rather than leave it out. Open
  is for what is not known
- DO record a fixture from a Dataverse environment for an observed or assumed row before much code is built on the
  row. Where the fixture disagrees with the row, the fixture wins and the row changes
- DO NOT mark a row proven on a test written by hand. A proven row names its fixture
- DO refer to a row by its id (column Id) in issues, pull requests and tests. An id is not reused

## Evidence

| Evidence | Meaning |
|---|---|
| A linked documentation page | Dataverse's documentation says so |
| Entity reference | The entity reference in Dataverse's documentation names the attribute and its values |
| Observed | Seen in a Dataverse environment or in a solution exported from one. Not documented |
| Assumed | Not documented and not yet shown by a fixture. Held to be true and built on |
| Design | The kernel decides |

## Status

| Status | Meaning |
|---|---|
| Proven | A fixture recorded from a Dataverse environment passes |
| Built | Code and hand-written tests exist |
| Differs | The code does something other than the evidence says |
| Absent | No code |
| Open | The behavior is not known |

The kernel builds the stacks of solution layers when it loads a workspace. No consumer reads the result of resolving
them: validation combines the copies of an entity from several solutions in the internal
`WorkspaceEntityMetadataProvider`, the workspace's lists of component instances keep the copy loaded last, and
`Resolve` has no caller ([gaps](gaps.md#2-whole-workload-workspace)). A row below with the status Built says the
mechanism exists, not that a consumer gets its result.

## Solution layers

| Id | Behavior | Evidence | Status | Code |
|---|---|---|---|---|
| L01 | A component instance has a stack of solution layers: the system layer at the base, managed layers above it, one unmanaged layer on top | [solution layers] | Built | `LayerStack` orders solution layers by kind, then by a number |
| L02 | A managed solution installed later sits above those installed before | [solution layers] | Built | The caller passes the order as a number |
| L03 | A patch sits with its parent solution, below solutions installed after the parent | [patches] | Absent | No notion of a patch |
| L04 | A pending upgrade sits above the base solution and its patches | [solution layers] | Absent | No notion of a pending upgrade |
| L05 | An update keeps the solution layer of the solution where it is | Assumed | Differs | A second import adds a second solution layer, at the order number the caller passes |
| L06 | An import may ask for the place of its managed layer among the others | Assumed | Absent | |
| L07 | Whether the publisher of a solution affects the place of its managed layer | | Open | |
| L08 | For a top-wins component type the top solution layer decides | [solution layers] | Built | `LayerStack.ResolveTopWins` |
| L09 | All unmanaged solutions share one unmanaged layer | [solution layers] | Differs | Each unmanaged solution project is loaded as a separate copy of the unmanaged layer. For a top-wins component type the highest order number wins. For a merged component type a later whole form is read as a difference (M20) |
| L10 | Solution layers exist for each component instance: the attributes, forms, views and relationships of an entity have solution layers of their own | [solution layers] | Differs | The workspace's lists of component instances hold an entity as one unit, from the solution loaded last. Validation combines the copies of an entity in the internal `WorkspaceEntityMetadataProvider`. No subcomponent has solution layers of its own |
| L11 | Uninstalling a managed solution brings the solution layer beneath into effect | [solution layers] | Built | `RemoveSolutionLayers`, in memory, with no dependency check |
| L12 | A solution layer records the properties it changed, apart from all properties of the component instance | [solution layer view] | Absent | A solution layer holds a whole component instance or a difference tree |
| L13 | A component instance has a state, its `componentstate`: published, unpublished, deleted | Entity reference, `componentstate` | Absent | `ComponentState` exists. No format reader sets it |

## Resolution by component type

| Id | Behavior | Evidence | Status | Code |
|---|---|---|---|---|
| R01 | Forms, sitemaps and app modules are merged | [solution layers] | Built | `FormMerger`, `SiteMapMerger`, `AppModuleMerger` |
| R02 | Ribbon customizations are merged. How is not documented | [update]; [solution layers] names only the component types of R01 | Open | `RibbonMerger` merges differences |
| R03 | The options of an option set from all managed layers are available. Uninstalling a solution restores the options as they were | [merge] | Differs | An option set is top wins |
| R04 | A custom security role is replaced by an import | [merge] | Built | Top wins |
| R05 | A predefined security role is merged: manually added privileges are removed, changed privilege levels are kept | [merge] | Absent | Every security role is top wins |
| R06 | Each label has its own solution layers | [solution layer view] | Absent | Labels travel with their component instance |
| R07 | An import never removes the base language label, creates a missing one from the first label available, and drops labels in languages the target environment does not have | Assumed | Absent | |

## Form and sitemap differences

In this section a node is an XML element of a form or a sitemap, and a mark is what a difference sets on a node: added,
modified or removed.

| Id | Behavior | Evidence | Status | Code |
|---|---|---|---|---|
| M01 | A managed solution holds only the differences of a form. Installing the solution merges them into the form in the solution layers beneath | [merge] | Built | `TreeMergeEngine` applies added, modified and removed nodes |
| M02 | A mark applies to the node it identifies and to no other | [Design](effective-metadata.md#solution-actions) | Differs | A single sibling of the same XML element name is matched without comparing identity keys. A target whose identity key value matches nothing falls back to its `name` XML attribute, its ordinal and its position: removing an unknown tab removes the only tab |
| M03 | A node is matched among the siblings of the same XML element name under a parent already matched. A node moved to another parent is removed from one and added to the other | Assumed | Built | `FindMatchingChild` looks among the children of the matched parent. No test moves a node |
| M04 | An identity key value that is a GUID matches whatever its case and braces | Assumed | Differs | Compared as text. A miss then falls on the first sibling |
| M05 | An identity key value that is not a GUID matches exactly, with case | Assumed | Differs | Compared as text, with case. A single sibling of the same XML element name is matched before its identity key is looked at (M02) |
| M06 | Identity keys: tab, section, cell, form column and control binding `id`; label `languagecode`; form library `libraryUniqueId`; event handler `handlerUniqueId`; event `name`, `attribute`, `control` and `relationship` together; control description `forControl`; sitemap area, group and subarea `Id`; sitemap title and description `LCID` | Assumed | Differs | Labels and sitemap titles have no identity key and match by position: changing the label of one language overwrites another. A handler matches by library name and function name, a library by its name, an event by `name`, `application` and `attribute` |
| M07 | A form row has no identity key. A cell is matched by its identity key across all form rows of its section | Assumed | Differs | A cell is matched within its form row, a form row by position |
| M08 | Of several siblings of one XML element name without an identity key none is tracked: a difference neither adds nor removes them. A single one on each side is matched | Assumed | Differs | Matched by position |
| M09 | A modified node carries every XML attribute of the node. An XML attribute it does not carry is removed | Assumed | Built | `ApplyModified` replaces the XML attributes. `ComputeDiff` copies the node |
| M10 | A removed node carries its XML attributes and no children | Assumed | Built | `ComputeDiff` |
| M11 | A node added where a node of the same identity exists replaces the XML attributes of the existing node and adds its children to it | Assumed | Differs | The node appears twice |
| M12 | Component elements that cannot be merged go to a conflicts tab | [merge] | Absent | |
| M13 | The conflicts tab takes added sections and cells whose parent is gone. A modified node whose target is gone is dropped and its added descendants are kept. Other orphans are dropped | Assumed | Differs | A node without a match is dropped with everything beneath it |
| M14 | Before Dataverse computes a difference, tabs, sections, event handlers and the component elements of a sitemap get their position among siblings as an ordinal, and a cell its place in the grid | Assumed | Absent | `ComputeDiff` writes no ordinal |
| M15 | A node whose position alone changed is marked modified | Assumed | Absent | |
| M16 | After a merge siblings are sorted by ordinal. At the same ordinal a node of the difference goes before a node without a mark | Assumed | Differs | Children with an ordinal sort before all children without one. A section added at ordinal 1 lands before the existing section |
| M17 | The merged component instance carries no ordinals and no marks | Assumed | Differs | `ordinalvalue` stays on the merged node |
| M18 | A form is whole when it carries no marks and no ordinals on tabs, sections and cells | Assumed | Absent | The lowest solution layer is taken as whole, every other as a difference |
| M19 | An unmanaged import takes whole forms only | Assumed | Absent | |
| M20 | The form in the unmanaged layer is the form in effect | [merge] | Differs | A whole form without marks above the lowest solution layer changes nothing |
| M21 | The difference of a managed layer is taken against the form that the managed layers beneath it merge to | Assumed | Absent | `ComputeDiff` takes two trees. Nothing calls it with the solution layers beneath |
| M22 | An exported difference holds only what changed | [merge] | Differs | `ComputeDiff` reports an unchanged label as added and removed, and one added form row as two added and one removed |
| M23 | When a solution layer changes, the solution layers above it are merged onto it again | Assumed | Built | `Resolve` merges the whole stack each time |
| M24 | Form merge is section by section. An unmanaged change to a section conceals managed changes to that section | [merge] | Absent | |
| M25 | Uninstalling a managed solution removes only the component elements of a form that it brought | [merge] | Built | Follows from merging the solution layers that remain. No test with a form |
| M26 | Overwriting customizations on import does not apply to merged component types | [merge], [update] | Absent | No import options |
| M27 | The new forms of an entity are interleaved with the existing ones in its list of forms | [merge] | Absent | The order of forms is not modeled |
| M28 | Sitemap differences hold changed, moved, added and removed component elements | [merge] | Built | `SiteMapMerger` on the same engine |
| M29 | A new component element of a sitemap goes to the bottom of its container | [merge] | Built | An added node without an ordinal is appended |

## Managed properties

| Id | Behavior | Evidence | Status | Code |
|---|---|---|---|---|
| P01 | A managed component instance states what may be customized above it. With customization off, nothing may | [properties] | Absent | The format package reads `IsCustomizable` for some component types and writes it back. Nothing applies it |
| P02 | An entity has more managed properties: display name, new forms, new charts, new views, hierarchical relationship, change tracking, search, other properties | [properties] | Absent | The kernel does not hold them |
| P03 | Managed properties take effect in a managed layer and change only by an update from the publisher of the solution | [properties] | Absent | |
| P04 | An unmanaged change to a component instance that is not customizable is left out without an error. For a component instance of a configured component type from another publisher it is refused | Assumed | Absent | |

## Solution operations

| Id | Behavior | Evidence | Status | Code |
|---|---|---|---|---|
| O01 | Importing a managed solution adds its managed layer | [solution layers] | Built | `ImportManagedLayer`, in memory |
| O02 | Update: the newer solution replaces the installed one. Component instances the newer solution lacks stay | [update] | Differs | A second import of a solution adds a second solution layer |
| O03 | Upgrade: as update, and component instances the newer solution lacks are deleted. Patches are rolled up | [update] | Absent | |
| O04 | Stage for upgrade: the newer solution is installed beside the older one, named with the suffix `_Upgrade`. Applying the upgrade deletes the older solution and its patches | [update], [patches] | Absent | |
| O05 | A newer solution has a higher solution version | [update] | Absent | |
| O06 | A patch needs its parent solution, the major and minor numbers of the parent's solution version and a higher build or revision number. A patch adds and changes, and removes nothing | [patches] | Absent | |
| O07 | Deleting a parent solution deletes its patches, in one transaction | [patches] | Absent | |
| O08 | Overwriting customizations on import removes unmanaged changes to the solution's top-wins component instances | [update] | Absent | |
| O09 | Removing the unmanaged layer of a component instance is refused when it is the only solution layer | [solution layer view] | Absent | |
| O10 | Managed component instances arrive published. Unmanaged changes to publishable component instances take effect on publish | [update], [dependencies] | Absent | L13 |
| O11 | Uninstalling a solution deletes its component instances, and is refused while something depends on them | [update], [dependencies] | Differs | Solution layers are removed with no check |
| O12 | A root component is included with all its subcomponents, with selected subcomponents, or as a shell | Entity reference, `rootcomponentbehavior` | Built | Read from the solution manifest and used when writing. No effect on solution layers |
| O13 | An import processes the component instances present in the solution, subcomponents included, and leaves the others as they are | Assumed | Built | A solution layer is added for each component instance present. For subcomponents of an entity, see L10 |
| O14 | An import runs in one transaction. A failure leaves nothing behind | Assumed | Absent | Solution layers are added one component instance after another |
| O15 | An upgrade compares the newer solution with the previous one, which the environment keeps, and processes only the component instances that changed. It does not do so when overwriting customizations is asked for, or when the previous solution zip is missing | Assumed | Absent | |
| O16 | Which component types that comparison covers | | Open | |

## Dependencies

| Id | Behavior | Evidence | Status | Code |
|---|---|---|---|---|
| D01 | Dataverse tracks dependencies between component instances, of three kinds: internal, published, unpublished | [dependencies] | Absent | The kernel holds no dependency |
| D02 | A component instance cannot be deleted while another depends on it | [dependencies] | Absent | |
| D03 | Export lists the component instances a solution needs and does not contain | [dependencies] | Absent | A solution manifest that the kernel creates gets an empty `MissingDependencies` |
| D04 | Import fails when a required component instance is neither in the solution nor in the target environment | [dependencies] | Absent | |
| D05 | A managed component instance depends only on managed component instances | [dependencies] | Absent | |
| D06 | A patch depends on its parent solution | [patches] | Absent | |
| D07 | A form depends on the attributes it shows, on the relationships of its lookups, on the views of its subgrids and on its script libraries | [dependencies] | Absent | The kernel extracts no reference. A control binding to an attribute that does not exist passes validation |
| D08 | An attribute that uses a global option set depends on the option set | [dependencies] | Absent | |
| D09 | A ribbon and a sitemap depend on web resources named through `$webresource:` | [dependencies] | Absent | |
| D10 | A plug-in step depends on its plug-in assembly. A workflow depends on its entity and on what it references | [dependencies] | Absent | |

## Component types

| Id | Behavior | Evidence | Status | Code |
|---|---|---|---|---|
| T01 | Component types are the values of the `componenttype` option set | [dependencies] | Built | `ComponentType` lists the component type codes. Some have a component type definition, fewer a C# class of their own |
| T02 | A configured component type is named in the solution manifest by name. Its component type code differs between environments | Assumed | Absent | In the kernel a component type is a component type code. Files of configured component types pass validation and are written back as text |
| T03 | A configured component type is top wins | Assumed | Absent | |
| T04 | A component instance of a configured component type is identified by the export key of its entity, and by its primary key where the entity has none | Assumed | Absent | |

## Documentation

| Cited as | Page |
|---|---|
| [solution layers] | Solution layers, application lifecycle management guide |
| [solution layer view] | Solution layers, maker guide: viewing solution layers, removing the unmanaged layer |
| [merge] | Understand how managed solutions are merged |
| [update] | Upgrade or update a solution |
| [patches] | Create patches to simplify solution updates |
| [properties] | Managed properties |
| [dependencies] | Dependency tracking, application lifecycle management guide |

[solution layers]: https://learn.microsoft.com/power-platform/alm/solution-layers-alm
[solution layer view]: https://learn.microsoft.com/power-apps/maker/data-platform/solution-layers
[merge]: https://learn.microsoft.com/power-platform/alm/how-managed-solutions-merged
[update]: https://learn.microsoft.com/power-apps/maker/data-platform/update-solutions
[patches]: https://learn.microsoft.com/power-platform/alm/create-patches-simplify-solution-updates
[properties]: https://learn.microsoft.com/power-platform/alm/managed-properties-alm
[dependencies]: https://learn.microsoft.com/power-platform/alm/dependency-tracking-solution-components
