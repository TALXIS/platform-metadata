# Component types

Status: **in progress**. The core of it is built: component types, the registry and the workspace API below. The
rules below decide where component-specific knowledge lives, so checks for every
component type can be added one at a time, by this repo and by others, and so the metamodel can be materialized for a
runtime other than Dataverse (`runtime-architecture.md`). Details belong in the code's XML documentation and in
`PublicAPI.*.txt`, not here.

## SOLID, as it applies here

- **Single responsibility.** Each of these is its own unit: a component type, the reader and writer of one type in one
  format, one rule, and one runtime binding. A type's definition does not also carry Dataverse import behaviour or
  SolutionPackager paths.
- **Open/closed.** Adding a component type, a rule, a format or a runtime adds files and changes none outside its own
  folder. The workspace, validators and summaries work through the registry, with no property, method or branch per
  type.
- **Liskov substitution.** Code written against the base component type works for every type: built-in or declared,
  with or without a class, on any runtime. Nothing outside a binding or format package asks which kind of type it has
  or casts down to find out.
- **Interface segregation.** Small, separate interfaces: identity, layout, merging (as `IComponentMerger` already is),
  reading, writing, rules. A rule gets a read-only context, not the whole workspace. The extension contract is only
  what extensions need (#131).
- **Dependency inversion.** Validation, packaging, txc and the build SDK depend on abstractions in core. Formats,
  runtime bindings and extensions plug in. Registries and validators are passed in, not static or created inside
  another class; defaults are put together in one place, for callers that want them. Core depends on nothing else.

## SolutionComponentFramework

The SolutionComponentFramework is this repo's own, runtime-neutral way to describe a component type. It takes its name
and shape from Dataverse's Solution Component Framework, without depending on Dataverse.

- **Every component type has a definition**: its name, its schema, its parent, how its components are identified, and
  how they are laid out.
- **The definition is data.** Built-in types ship their definitions in this repo. Other types are declared by solution
  metadata, which is their source of truth. In a Dataverse solution, that metadata is a table with `IsSolutionAware`
  plus its `solutioncomponentconfiguration` row (#157).
- **Some types also have a class with a typed model**, behind the same interface whatever runtime or format they come
  from. Built-in types and well-known declared types get one in this repo; extensions can add their own. A declared type
  without a class is still fully usable, with its components read by column name.
- **A class never overrides the definition.** A class whose type no loaded metadata declares does nothing. When a class
  and the definition disagree, for example about a column, the definition wins and the type reports it.
- **Types are keyed by name.** Parts such as form tabs have no type code (#56), and Dataverse assigns codes to declared
  types per environment. A type code is a fact about one Dataverse environment, not about the type.
- **Definitions come from the effective metadata** of #155: the solution, its dependencies and an optional baseline.
  Until that exists, they come from every solution the workspace loads.

## What is hidden, and from whom

Three things vary below the model, and only a small part of the repo may know about each.

- **Runtime**: where the metamodel is materialized. Today that is Dataverse.
- **Style**: how Dataverse materializes a type. This exists only in the Dataverse binding.
  - *Legacy platform*: a fixed type code, and definitions in `customizations.xml`.
  - *Transitional*: a fixed type code, but its own files, such as canvas apps, environment variables and code
    components.
  - *Solution Component Framework*: Dataverse's own form of a declared type.
- **Format**: how a solution is serialized. Today that is the SolutionPackager folder. The sources planned in
  `runtime-architecture.md` (a solution zip, a live environment, snapshots) are further formats.

| Part of the repo | Knows runtime and style | Knows format |
|---|---|---|
| Component types, their definitions and models, in core | no | no |
| The binding for a runtime, such as Dataverse | yes | no |
| The package for a format, such as `Serialization.Xml` | its runtime's | yes |
| Everything else: validation, packaging, merging, query, data migration, txc, the build SDK, extensions | no | no |

A type code, style, path, file name or folder layout outside a binding or a format package is a leak to fix.
`ComponentDefinition` and its registry are gone, split along these lines:

- the Dataverse facts about a type (its code, aliases, parent, whether it is customizable or can be deleted) are in the
  Dataverse binding, `TALXIS.Platform.Metadata.Dataverse`, as `DataverseComponentTypes`, next to
  `DataverseSystemColumns`;
- the SolutionPackager folder layout is internal to `Serialization.Xml`;
- the runtime-neutral definition is the component type in core.

Known leaks, left for follow-ups:

- The `ComponentType` enum is still in core, because the solution manifest model (`RootComponent.Type`,
  `AppModuleMetadata`) holds type codes. It moves to the binding once the manifest model holds type names.
- `SolutionManifestValidator` in `Validation` maps type codes to type names itself.

## Core

- **One public base type for component types, generic over the component's model**: `SolutionComponentType` and
  `SolutionComponentType<T>`, with a name, an optional parent and how a component's key is read. The built-in types are
  in `SolutionComponentTypes`, named as Dataverse names them, and written in code. Readers, rules and workspace
  queries are written against it. It stays small; what only some types have, such as merging, is a separate interface.
- **The workspace returns components by type**, instead of a list property per type: `GetComponents`, `Find`, `Add`
  and `Remove`, which also removes the components that belong to the removed one.
- **A component is identified by its type's name and its key** (`ComponentIdentity`). Keys compare ignoring case and,
  for GUIDs, formatting. Layering, merging and source tracking use this identity, and a merger is chosen by type.
- **The registry is per workspace** (`Workspace.Types`). It holds the built-in types, and will hold the types the loaded
  metadata declares and extensions' types.
- **Core stays portable**: `netstandard2.0` and `net462` for the plug-in sandbox (#149, #159), AOT and WASM compatible
  (`runtime-architecture.md`). No code loading, no file access, no reflection-based discovery, and singletons rather
  than static abstract members.

## Code layout

- One folder and namespace for each type that has a class, named after the type in the plural (`SystemForms`, not
  `Forms`, which Dataverse's type 24 owns, #55). Child types and parts live in their parent's folder.
- Each package uses the same folder names for its share of a type, so everything about flows is under `*/Workflows/`.
- IDE0130 (namespace matches folder) is enforced in core. `Serialization.Xml` keeps its template folders in one
  namespace (#94).

## Diagnostics

- **One model.** A component problem is a core `Diagnostic` with the component's type, its identity and,
  optionally, a path inside it. Per-type wrappers such as `FlowDiagnostic` go away. The workspace keeps all of them in
  one list.
- **The code reaches every consumer.** Readers and validators report the same `Diagnostic`; there is no separate
  result type to map into.
- **Every rule has a descriptor**: code, title and default severity. The registry rejects a code outside its owner's
  prefix or range.
- **A code keeps its meaning forever** (#47). A shipped-codes list, checked by a test, makes removing or reusing a code
  fail. Numbers are taken when a PR merges (#47).
- **Existing families stay as they are**: `TXM` (Validation), `TXQ` (queries, ranges in `query.md`), `TXR`
  (platform-runtime) and `FLOW001`–`FLOW011`. Extensions claim a prefix of their own.
- **Rules about the model are runtime-neutral.** A rule that only holds on Dataverse lives in the Dataverse binding,
  under that binding's codes.
- **Severity** is set as it is today: per code with MSBuild's `NoWarn` and `WarningsAsErrors` (tools-devkit-build#113),
  and by validator options (#131). `DiagnosticSeverity` has only Error and Warning.

## Extensions

- An extension is a class library that references core. It adds rules, and classes for the types its own solutions
  declare.
- It registers explicitly, through one entry point that an assembly attribute names.
- This repo's own rules use the same contract, so the contract is always enough.
- Hosts find extensions their own way. The build SDK uses an MSBuild item passed to `ValidateSolution`; txc and a
  language server use an option or the project.
- Loading code lives in its own package for modern .NET, never in core.
- A reused MSBuild node must not lock an extension's DLL, nor load the same assembly twice (tools-devkit-build#112).
- `PublicApiAnalyzers` guards the public API of every package: a change that is not in `PublicAPI.*.txt` fails the build.

## Related work

- #155, metamodel layering: the effective metadata this relies on. It takes its component identity from here.
- `runtime-architecture.md`: the runtime this keeps the model ready for, its planned sources, and its constraints.
- Branch `claude/peaceful-curie-7d6m9b`: form, view and sitemap rules numbered TXM027–TXM037, which master has since
  taken. They wait for open question 1.
- #56, #49, #46: types without codes, and the CLI reading behaviour from the model. A registry keyed by name covers
  them.
- #64: a language server needs ranges, where diagnostics have only a start position today.
- tools-cli#99: per-type commands, a possible use of the extension contract.

## Open questions

1. **Do built-in rule codes show their component type?** Either one prefix per type, as `FLOW` does, or one `TX` family
   with a range per type, as `TXQ` has, which is closer to #47.
2. **The Dataverse styles.** Is "transitional" the right name and boundary, and which types belong to it?
3. ~~Built-in definitions as data.~~ Decided: in code, in `SolutionComponentTypes`. Declared types are data.
4. ~~Where the Dataverse binding lives.~~ Decided: its own package, `TALXIS.Platform.Metadata.Dataverse`.
5. **Declarations that no loaded solution has**, before #155: should they come from a referenced package or an
   environment?
6. **A severity override that is not MSBuild-only**, for txc and a language server, such as `.editorconfig`.
7. **What extensions may add besides rules and classes**, for example readers for new formats, bindings for other
   runtimes, or per-type commands.
