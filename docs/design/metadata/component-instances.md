# Component instances

A component instance in memory: its values, its subcomponents, the solution it came from, and which of its values are
behavior and which are presentation.

## Example

## How it works

<!-- K117 -->
| Aspect | Content | Force |
|---|---|---|
| Behavior | What is required, valid, allowed and computed | Holds for every caller; enforced by the runtime |
| Presentation | Layout, order and formatting | Advice to a channel |

## Rules

<!-- K119 -->
- DO keep behavior apart from presentation

<!-- K180 -->
- DO remove a component instance's subcomponents and component elements with it

<!-- K186 -->
- DO identify a component instance by the name of its component type and its component instance id

<!-- K187 -->
- DO compare GUID component instance ids ignoring case and formatting. Other component instance ids compare exactly,
  with case

<!-- K188 -->
- DO include the parent component instance in the component instance id of a subcomponent. Attributes with the same
  logical name in different entities are different component instances

<!-- K189 -->
- DO give a C# type to what others rely on: identity, names, labels in every language, attribute types and each
  reference to another component instance

<!-- K191 -->
- DO let a component type definition state which properties and component elements of its component instances are
  behavior and which are presentation. Behavior is what is required, valid, allowed or computed, declared so that a
  runtime can enforce it for every caller; presentation is layout, order and formatting

<!-- K192 -->
- DO record the origin of a component instance as the identity of its metadata source and a position in it, for
  diagnostics and for writing back

<!-- K193 -->
- DO NOT keep a file name, a document or a component type code in the loaded metadata

## How Dataverse does it

## Acceptance

## Related
