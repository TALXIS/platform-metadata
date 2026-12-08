# Component types

Status: **proposal**, for review. The rules below decide where component-specific knowledge lives, so checks for every
component type can be added one at a time, by this repo and by others. Details belong in the code's XML documentation
and in `PublicAPI.*.txt`, not here.

## What is hidden, and from whom

Two things vary between components, and only a small part of the repo may know about either.

- **Style**: how Dataverse defines a component type.
  - *Legacy platform*: a fixed type code, and definitions in `customizations.xml`.
  - *Transitional*: a fixed type code, but its own files, such as canvas apps, environment variables and code
    components.
  - *SolutionComponentFramework*: a solution-aware table, whose type code each environment assigns, and whose records
    are laid out as its `solutioncomponentconfiguration` says.
- **Format**: how a solution is serialized. Today that is the SolutionPackager folder. Later it can be a packed
  solution, Dataverse source control, or a live environment.

| Part of the repo | Knows style | Knows format |
|---|---|---|
| A component type's own class | yes | no |
| The package for a format, such as `Serialization.Xml` | yes | yes |
| Everything else: validation, packaging, merging, query, data migration, txc, the build SDK, extensions | no | no |

Everything else works with component types and their typed models only. A path, file name, folder layout or type number
outside a format package is a leak to fix.

## Component types

- **One public base type, generic over the component's model**, for every style. Readers, rules and workspace queries
  are written against it, so a platform type and a SolutionComponentFramework type are used the same way.
- **The style is not public.** A type states it once, when it is created. Only the SolutionComponentFramework style is
  open to extensions; platform and transitional types come from Dataverse.
- **Types are keyed by name.** SolutionComponentFramework type codes differ between environments (`architecture.md`),
  and parts such as form tabs have no code at all (#56). A type code is a fact about one environment.
- **Solution metadata is the source of truth for SolutionComponentFramework types.** A table with `IsSolutionAware`, and
  its `solutioncomponentconfiguration` row (#157), declare the type and the layout of its records. Declarations come
  from the effective metadata of #155: the solution, its dependencies and an optional environment baseline. Until that
  exists, they come from every solution the workspace loads.
- **Well-known SolutionComponentFramework types are classes in this repo**, with typed models, chosen by how often they
  appear in real solutions. Other declared SolutionComponentFramework tables get one untyped type whose records are read
  by column name.
  - A class whose table no loaded metadata declares does nothing.
  - When a class and the metadata disagree, for example about a column, the metadata wins and the type reports it.
- **The registry is per workspace.** It holds the types modelled in code, the SolutionComponentFramework types the
  metadata declares, and extensions' types.
  - The static `ComponentDefinitionRegistry` stays for compatibility. tools-cli reads `Name`, `TypeCode`, `Aliases`,
    `Identity`, `HasParent` and `RootComponent` from it.
  - Its SolutionPackager fields (`Directory`, `FilePattern`, `SerializedName`, `SerializedPath`) and `Layout/` describe
    a format, so they move into the SolutionPackager format's package.
- **Core stays safe for the plug-in sandbox** (#149, #159): no code loading, no file access, and singletons rather than
  static abstract members.

## Code layout

- One folder and namespace for each type modelled in code, named after the type in the plural: after the `ComponentType`
  member for platform types (`SystemForms`, not `Forms`, which type 24 owns, #55), and after the table for
  SolutionComponentFramework types.
- Child types and parts live in their parent's folder.
- Each package uses the same folder names for its share of a type, so everything about flows is under `*/Workflows/`.
  Style and format code stays inside the format packages.
- IDE0130 (namespace matches folder) is enforced in core. `Serialization.Xml` keeps its template folders in one
  namespace (#94).

## Diagnostics

- **One model.** A component problem is a core `Diagnostic` with the component's type, its identity (from #155) and,
  optionally, a path inside it. Per-type wrappers such as `FlowDiagnostic` go away. The workspace keeps all of them in
  one list.
- **The code reaches every consumer.** A component diagnostic becomes a `ValidationResult` with its own code. Today flow
  results still carry `TXM000` (#161).
- **Every rule has a descriptor**: code, title and default severity. The registry rejects a code outside its owner's
  prefix or range.
- **A code keeps its meaning forever** (#47). A shipped-codes list, checked by a test, makes removing or reusing a code
  fail. Numbers are taken when a PR merges (#47).
- **Existing families stay as they are**: `TXM` (Validation), `TXQ` (queries, ranges in `query.md`), `TXR`
  (platform-runtime) and `FLOW001`–`FLOW011`. Extensions claim a prefix of their own.
- **Severity** is set as it is today: per code with MSBuild's `NoWarn` and `WarningsAsErrors` (tools-devkit-build#113),
  and by validator options (#131). `DiagnosticSeverity` has only Error and Warning.

## Extensions

- An extension is a class library that references core. It adds rules, and typed SolutionComponentFramework types for
  its own tables.
- It registers explicitly, through one entry point that an assembly attribute names.
- This repo's own rules use the same contract, so the contract is always enough.
- Hosts find extensions their own way. The build SDK uses an MSBuild item passed to `ValidateSolution`; txc and a
  language server use an option or the project.
- Loading code lives in its own package for modern .NET, never in core.
- A reused MSBuild node must not lock an extension's DLL, nor load the same assembly twice (tools-devkit-build#112).
- `PublicApiAnalyzers` guards the contract in core, `Serialization.Xml` and `Validation`, as it already does in `Query`.

## Related work

- #155, metamodel layering: the identity contract and effective metadata this relies on. Its slices land first.
- Branch `claude/peaceful-curie-7d6m9b`: form, view and sitemap rules numbered TXM027–TXM037, which master has since
  taken. They wait for open question 1.
- #56, #49, #46: types without codes, and the CLI reading behaviour from the model. A registry keyed by name covers
  them.
- #64: a language server needs ranges, where diagnostics have only a start position today.
- tools-cli#99: per-type commands, a possible use of the extension contract.

## Open questions

1. **Do built-in rule codes show their component type?** Either one prefix per type, as `FLOW` does, or one `TX` family
   with a range per type, as `TXQ` has, which is closer to #47.
2. **The style list.** Is "transitional" the right name and boundary, and which types belong to it?
3. **SolutionComponentFramework declarations that no loaded solution has**, before #155: should they come from a
   referenced package or an environment?
4. **A severity override that is not MSBuild-only**, for txc and a language server, such as `.editorconfig`.
5. **What extensions may add besides rules and SolutionComponentFramework types**, for example readers for new formats,
   or per-type commands.
