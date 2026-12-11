# Dependencies

Which component instances need which others, how the kernel finds them, and what they prevent.

## Example

## How it works

<!-- K248 -->
The declared references and the component instance dependencies are two graphs. References say which solutions are
available; component instance dependencies say what is used.

<!-- K322 -->
### Between component instances

A component instance depends on another when it refers to it. References are members of component instances, so the
kernel builds the dependency graph from the effective metadata and keeps it up to date with the effective metadata.
The kinds of dependency follow Dataverse's.

<!-- K324 -->
### Between solutions

The kernel derives the dependencies between solutions: a solution depends on another when one of its
component instances needs a component instance the other solution provides. The kernel compares them with what the
solution declares: the references of its solution project, and the missing dependencies recorded in its manifest.

<!-- K325 -->
### References from outside a solution

Documents outside a solution refer to component instances. An acceptance test names an app module, a tab or an
attribute. A script or a plug-in names an entity and its attributes. A description of a business process names the
component instances that implement the process. Code outside the kernel finds each such reference and reports it as a
document, a position and a component instance identity, and the kernel resolves it against the effective metadata.

<!-- K329 -->
### Uses of the graph

| Use | Description |
|---|---|
| Missing dependencies | A reference that resolves to nothing, or to a solution that is not referenced |
| Order | A solution cannot install before what it needs |
| Removal | A component instance or a solution cannot be removed while something depends on it |
| Impact | Everything that uses a component instance, across solutions, before it is changed |
| Invalidation | After a change, what has to be checked again |
| Refactoring | Renaming a component instance changes every reference to it |

## Rules

<!-- K190 -->
- DO build the dependency graph from references in the metadata, never by searching text

<!-- K247 -->
- DO report as an error a component instance that needs something from a solution that is not referenced, and a
  reference cycle

<!-- K326 -->
- DO report an external reference that resolves to nothing as a diagnostic at its position

<!-- K327 -->
- DO include external references in impact analysis and in rename

<!-- K328 -->
- DO NOT make the kernel read the format of such a document. Code outside the kernel does

## How Dataverse does it

<!-- K323 -->
| Component type | Depends on |
|---|---|
| Control binding | An attribute |
| View | The attributes it shows and filters by |
| Relationship | Both entities |
| Subarea of a sitemap | An entity |
| App module | Its component instances |
| Plug-in step | Its message, its entity and its `plugintype` |
| Attribute | A global option set |

<!-- K531 K532 K533 K534 K535 K536 K537 K538 K539 K540 -->
| Id | Behavior | Evidence |
|---|---|---|
| D01 | Dataverse tracks dependencies between component instances, of three kinds: internal, published, unpublished | [dependencies] |
| D02 | A component instance cannot be deleted while another depends on it | [dependencies] |
| D03 | Export lists the component instances a solution needs and does not contain | [dependencies] |
| D04 | Import fails when a required component instance is neither in the solution nor in the target environment | [dependencies] |
| D05 | A managed component instance depends only on managed component instances | [dependencies] |
| D06 | A patch depends on its parent solution | [patches] |
| D07 | A form depends on the attributes it shows, on the relationships of its lookups, on the views of its subgrids and on its script libraries | [dependencies] |
| D08 | An attribute that uses a global option set depends on the option set | [dependencies] |
| D09 | A ribbon and a sitemap depend on web resources named through `$webresource:` | [dependencies] |
| D10 | A plug-in step depends on its plug-in assembly. A workflow depends on its entity and on what it references | [dependencies] |

<!-- K545 -->
| Cited as | Page |
|---|---|
| [patches] | Create patches to simplify solution updates |
| [dependencies] | Dependency tracking, application lifecycle management guide |

<!-- K546 -->
[patches]: https://learn.microsoft.com/power-platform/alm/create-patches-simplify-solution-updates
[dependencies]: https://learn.microsoft.com/power-platform/alm/dependency-tracking-solution-components

## Acceptance

<!-- K614 -->
- a solution that extends a system entity and another vendor's entity validates with every reference resolved

<!-- K615 -->
- a reference that resolves to nothing is an error, and one that cannot be decided is reported as incomplete coverage

<!-- K649 -->
- the kernel refuses an uninstall or removal that an environment would refuse, for the same dependency

## Related
