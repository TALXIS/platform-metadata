# Form and sitemap differences

How a managed solution stores only its changes to a form or a sitemap, and how those changes are applied.

## Example

## How it works

<!-- K297 -->
Applying a difference and computing one are exact inverses, and both match Dataverse: the computed difference of a
managed solution is the one Dataverse exports, and applying a difference gives the component instance Dataverse shows.
Both directions are needed: to resolve solution layers, to write a managed solution, and to say what an edit to an
inherited component instance adds to the solution being edited.

<!-- K481 -->
### Form and sitemap differences

In this section a node is an XML element of a form or a sitemap, and a mark is what a difference sets on a node: added,
modified or removed.

## Rules

<!-- K291 -->
- DO match XML elements by identity, never by position where an identity exists
  ([component elements](../metadata/component-elements.md)). Dataverse matches an XML element among the siblings
  under a matched parent, so a difference that Dataverse exports writes a move as a removal and an addition

<!-- K292 -->
- DO report a mark whose target XML element is absent. Such a mark changes nothing and never applies to a neighboring
  XML element

<!-- K293 -->
- DO merge forms section by section. An unmanaged change to a section conceals what managed layers do to that section,
  later updates included; unchanged sections keep receiving those updates

<!-- K294 -->
- DO keep what cannot be merged. As Dataverse does, put the component elements of a form that cannot be merged on a
  tab of their own for a person to place, and report them

<!-- K295 -->
- DO put a new component element of a sitemap at the bottom of its parent component element unless the difference
  places it

<!-- K296 -->
- DO compute the contribution of an unmanaged solution, whose source files hold the whole component instance, as the
  difference from what lies beneath it

<!-- K483 -->
| Id | Behavior | Evidence |
|---|---|---|
| M02 | A mark applies to the node it identifies and to no other | [Design](#solution-actions) |

## How Dataverse does it

<!-- K199 -->
A difference that Dataverse exports writes a move as a removal and an addition
([conformance](#how-dataverse-does-it))

<!-- K289 -->
### Solution actions

A merged component instance travels in a managed solution as a difference: one solution layer brings a form, another
only the section it adds to that form. The difference marks XML elements as added, modified or removed, and carries
ordinals that place them among their sibling XML elements. An XML element without a mark is only the path to a marked
one.

<!-- K290 -->
| Step | Effect |
|---|---|
| Packaging | Computes the difference between the component instance in the solution and the one it was built on |
| Installing | Applies the difference to what the environment has |
| Uninstalling | Removes what that solution added and nothing else |

<!-- K482 K484 K485 K486 K487 K488 K489 K490 K491 K492 K493 K494 K495 K496 K497 K498 K499 K500 K501 K502 K503 K504 K505 K506 K508 K509 K510 -->
| Id | Behavior | Evidence |
|---|---|---|
| M01 | A managed solution holds only the differences of a form. Installing the solution merges them into the form in the solution layers beneath | [merge] |
| M03 | A node is matched among the siblings of the same XML element name under a parent already matched. A node moved to another parent is removed from one and added to the other | Assumed |
| M04 | An identity key value that is a GUID matches whatever its case and braces | Assumed |
| M05 | An identity key value that is not a GUID matches exactly, with case | Assumed |
| M06 | Identity keys: tab, section, cell, form column and control binding `id`; label `languagecode`; form library `libraryUniqueId`; event handler `handlerUniqueId`; event `name`, `attribute`, `control` and `relationship` together; control description `forControl`; sitemap area, group and subarea `Id`; sitemap title and description `LCID` | Assumed |
| M07 | A form row has no identity key. A cell is matched by its identity key across all form rows of its section | Assumed |
| M08 | Of several siblings of one XML element name without an identity key none is tracked: a difference neither adds nor removes them. A single one on each side is matched | Assumed |
| M09 | A modified node carries every XML attribute of the node. An XML attribute it does not carry is removed | Assumed |
| M10 | A removed node carries its XML attributes and no children | Assumed |
| M11 | A node added where a node of the same identity exists replaces the XML attributes of the existing node and adds its children to it | Assumed |
| M12 | Component elements that cannot be merged go to a conflicts tab | [merge] |
| M13 | The conflicts tab takes added sections and cells whose parent is gone. A modified node whose target is gone is dropped and its added descendants are kept. Other orphans are dropped | Assumed |
| M14 | Before Dataverse computes a difference, tabs, sections, event handlers and the component elements of a sitemap get their position among siblings as an ordinal, and a cell its place in the grid | Assumed |
| M15 | A node whose position alone changed is marked modified | Assumed |
| M16 | After a merge siblings are sorted by ordinal. At the same ordinal a node of the difference goes before a node without a mark | Assumed |
| M17 | The merged component instance carries no ordinals and no marks | Assumed |
| M18 | A form is whole when it carries no marks and no ordinals on tabs, sections and cells | Assumed |
| M19 | An unmanaged import takes whole forms only | Assumed |
| M20 | The form in the unmanaged layer is the form in effect | [merge] |
| M21 | The difference of a managed layer is taken against the form that the managed layers beneath it merge to | Assumed |
| M22 | An exported difference holds only what changed | [merge] |
| M23 | When a solution layer changes, the solution layers above it are merged onto it again | Assumed |
| M24 | Form merge is section by section. An unmanaged change to a section conceals managed changes to that section | [merge] |
| M25 | Uninstalling a managed solution removes only the component elements of a form that it brought | [merge] |
| M27 | The new forms of an entity are interleaved with the existing ones in its list of forms | [merge] |
| M28 | Sitemap differences hold changed, moved, added and removed component elements | [merge] |
| M29 | A new component element of a sitemap goes to the bottom of its container | [merge] |

<!-- K545 -->
| Cited as | Page |
|---|---|
| [merge] | Understand how managed solutions are merged |

<!-- K546 -->
[merge]: https://learn.microsoft.com/power-platform/alm/how-managed-solutions-merged

## Acceptance

<!-- K297 -->
Fixtures recorded from an environment prove this for every case above, in both directions.

<!-- K617 -->
- forms, sitemaps, app modules and ribbons resolve as fixtures recorded from an environment say they do

## Related
