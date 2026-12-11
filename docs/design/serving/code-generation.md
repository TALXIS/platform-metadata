# Code generation

Typed C# and TypeScript code generated from the effective metadata, and what the generated code may rely on.

<!-- K211 -->
### Code generation

Plug-ins, scripts, controls and tests are imperative code that names entities, attributes, option sets and messages. A
generator turns the effective metadata into C# or TypeScript types, so that the compiler checks that code against the
metadata. No environment is needed: the input is the workspace, dependencies included.

## Example

## How it works

<!-- K212 -->
| Generated from | C# | TypeScript |
|---|---|---|
| Entity and its attributes | Early-bound class with typed properties | Interface for Web API payloads; attribute and control names of a form |
| Option set | Enumeration | Union or enumeration |
| Lookup and relationship | Typed reference and navigation | Typed reference and navigation |
| Custom API and action | Request and response classes | Request and response TypeScript types |
| Validation | | Schema for each entity's payload, for checks at run time |
| Data access of a code app | | A typed data model and typed access to the Web API, for the entities its solution project states |

## Rules

<!-- K213 -->
- DO generate from the effective metadata, never from files or from an environment directly

<!-- K214 -->
- DO keep the C# output compatible with code written against the early-bound classes of Dataverse's own tooling, and the
  TypeScript output compatible with the Client API typings in common use, so that existing code compiles

<!-- K215 -->
- DO make output deterministic: stable order, no timestamps, no machine-specific content

<!-- K216 -->
- DO carry the component instance identity on every generated member, so that a symbol in code maps back to its
  component instance for impact analysis and rename ([external
  references](../layering/dependencies.md#references-from-outside-a-solution))

<!-- K217 -->
- DO let a project state which entities and messages it uses, and generate those only

<!-- K218 -->
- DO make the TypeScript output serve a code app, wherever it is hosted: the data model and data access such a
  code app generates from solution files today come from this generator

<!-- K219 -->
- DO regenerate from a metadata delta only what changed

<!-- K220 -->
- DO NOT edit generated code, or let a generator read or write files. A process host places the text

<!-- K221 -->
- DO build C# output from syntax nodes, not from text templates or CodeDOM

<!-- K222 -->
- DO emit one C# file for each entity

## How Dataverse does it

## Acceptance

<!-- K223 -->
Test: removing or renaming an attribute fails the build of every plug-in and script that uses it, before any import.

<!-- K642 -->
8. the code of plug-ins, scripts and code apps in the workspace compiles against C# and TypeScript types generated from
   the workspace, and a removed attribute fails that build

## Related
