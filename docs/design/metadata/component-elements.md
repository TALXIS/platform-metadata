# Component elements

The parts inside a component instance, such as the tabs and fields of a form, and how each is identified and addressed.

<!-- K196 -->
### Component elements

A component element is a piece of a component instance without solution identity of its own. A form has tabs, form
columns, sections, form rows, cells and control bindings; a sitemap has areas, groups and subareas. The kernel
traverses, checks and changes a component element as it does a component instance, and a validation rule, a dependency
or a solution layer can point at it.

## Example

## How it works

<!-- K195 -->
What the kernel does not give a C# type may be carried as a neutral tree, such as the body of a form or a sitemap. The
tree merges and serializes without the kernel knowing every kind of XML element in it. Component elements that tools
address, such as tabs, sections and control bindings, stay reachable as component elements with an identity.

<!-- K197 -->
| Term | Meaning |
|---|---|
| Identity | Stable: names the same component element in every solution layer, in every metadata source and after every change |
| Address | Locates a component element in one component instance as that component instance is at one point in time; may count positions |

## Rules

<!-- K198 -->
- DO identify a component element by its kind, such as tab or section, and the value of its declared identity key,
  within its component instance. An identity key value is unique there only: the same values recur in copies of a form

<!-- K199 -->
- DO keep the place of a component element in the tree (tab, section, form row) out of its identity. A moved
  component element is the same component element in the metadata.

<!-- K200 -->
- DO list the identity keys of each kind of component element in order of preference: an id, a name, whatever else the
  format offers. The first one present identifies the component element; the others stay usable for lookup, because
  scripts and code components address tabs, sections and control bindings by name through the Client API

<!-- K201 -->
- DO give a component element without a declared identity key, such as a form row, an address only: its nearest
  identified ancestor and the path below it with positions

<!-- K202 -->
- DO NOT point at an address from anything that must hold across changes or solution layers. A difference in a
  solution layer, a reference or a dependency points at an identified component element and states a placement

<!-- K203 -->
- DO use one identity for matching component elements across solution layers, addressing them in workspace edits and in
  the kernel's C# API, locating diagnostics and following references

<!-- K204 -->
- DO NOT add identity key values when reading a solution or writing it back unchanged. The workspace edit that creates,
  moves or changes a component element assigns a missing identity key value where the format allows one

<!-- K205 -->
- DO give the identity of a component element one canonical text form for diagnostics, the kernel's C# API and
  tools. In the metadata it is a value, not a string to be parsed

## How Dataverse does it

## Acceptance

## Related
