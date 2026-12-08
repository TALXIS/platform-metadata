# Component types and diagnostics

Status: **proposal**, for review. Nothing here is built yet, except the core `Diagnostic` (#159) and flows reporting
with it (#161).

The library will gain checks for every component type one rule at a time, and people outside this repo, such as the
build SDK and customers with their own SCF components, must be able to add rules of their own. This
note records how component types are modelled, how rules and their diagnostics are organised, and how others extend
them, so each later change follows the same shape.

## Terms

- **Component type**: a kind of solution component. Either a **platform type**, with a fixed Dataverse type code
  (Entity = 1, Workflow = 29, SystemForm = 60, ...), or an **SCF type**, a solution-aware table registered through the
  Solution Component Framework, whose type code is assigned per environment.
- **Component**: one instance of a type in a solution, such as one flow or one record of an SCF table.
- **Reader**: turns files into a component and reports what stops it from being read.
- **Rule**: checks a component that was read, and reports problems with it.
- **Diagnostic**: one problem, `TALXIS.Platform.Metadata.Diagnostic`: code, severity, message, optional location.
- **Extension**: an assembly outside this repo that adds rules.

## Where component types come from

**Platform types are defined in code.** Dataverse fixes them, so this repo describes each with a row in the component
type registry (today `ComponentDefinitionRegistry`) and, when we read its content, a typed model.

**SCF types are defined by solution metadata, and only by it.** A solution defines an SCF type with:

- the table, `Entities/<table>/Entity.xml` with `<IsSolutionAware>1</IsSolutionAware>`;
- its row in `Assets/solutioncomponentconfigurations.xml` (#157), which says how its records are laid out:
  `fileformat` (XML or JSON), `filescope` (one file per record or one per table), `isonetoonechildcomponent`;
- the records themselves, in that layout.

Code never defines an SCF type, its identity or its layout. Code may only **bind** to an SCF type by its table's logical
name, to give its records a typed view and to attach rules. A binding to a table that no metadata defines does nothing.
When a typed view and the metadata disagree, for example a column the view reads is not on the table, the metadata wins
and the binding reports a diagnostic.

The definition is often in another solution than the records (see "Not covered yet" in `architecture.md`). The
workspace therefore resolves SCF types from every solution it loads, not only the one being validated. Where the
definition is in no loaded solution, see the open questions.

## Model

```csharp
// What the registry, packager, layering and diagnostics work with.
public abstract class SolutionComponentType
{
    public abstract string Name { get; }                // stable key: "Workflow", or the table name for SCF
    public abstract ComponentDefinition Definition { get; }   // layout and identity
}

// Platform types: one class each, generic over the typed model readers and rules use.
public abstract class PlatformComponentType<TComponent> : SolutionComponentType where TComponent : MetadataBase { }
public sealed class WorkflowComponentType : PlatformComponentType<WorkflowMetadata> { }

// SCF types: built from solution metadata, never subclassed per table.
public sealed class ScfComponentType : SolutionComponentType
{
    public string TableLogicalName { get; }
    public ScfFileFormat FileFormat { get; }       // from solutioncomponentconfiguration
    public ScfFileScope FileScope { get; }
}

// A record of any SCF table, columns by name; typed views derive from it.
public class ScfRecord : MetadataBase { /* GetString, GetGuid, ... */ }

[ScfTable("connectionreference")]
public sealed class ConnectionReferenceRecord : ScfRecord { public string? ConnectorId => GetString("connectorid"); }
```

- **Registry per workspace.** It starts with the platform types and adds the SCF types the loaded solutions define. The
  static `ComponentDefinitionRegistry.GetByName` / `GetByType` stay, backed by the platform types, because tools-cli
  calls them.
- **Generics over the typed model, not over the type object.** Readers and rules are `IComponentReader<TComponent>` and
  `ComponentRule<TComponent>`. An SCF table without a typed view is handled as `ScfRecord`; adding a view later changes
  only the type argument of its rules.
- **Singletons, not static abstract members.** Core targets `netstandard2.0` and `net462` for the plug-in sandbox, so
  platform types are instances such as `SolutionComponentTypes.Workflow`.
- **Common SCF tables get typed views in this repo**, under `Components/Scf/`, chosen by how often they appear in
  real solutions.

## Layout

One folder and namespace per platform type we read, named after its `ComponentType` member in the plural. Child types
live in their parent's folder (the registry's `HasParent` / `RootComponent` decides). Types we do not read get no folder;
their registry row is enough.

```
src/TALXIS.Platform.Metadata/
├── Diagnostic.cs, SourceLocation, MetadataBase, Label           shared by every type
├── ComponentType.cs, ComponentDefinition*.cs, SolutionComponentType*.cs
└── Components/
    ├── Entities/        EntityMetadata, AttributeMetadata, Attributes/, keys
    ├── Workflows/       WorkflowMetadata, FlowDefinitionMetadata, WorkflowComponentType, Rules/
    ├── SystemForms/  SavedQueries/  AppModules/  ...
    └── Scf/             ScfComponentType, ScfRecord, typed views
```

Every folder uses the same names: `<Type>Metadata` for a component, `<Part>Metadata` for a part of one,
`<Type>ComponentType` for the type, `Rules/` for its rules. Packages that do per-type work (`Serialization.Xml`,
`Validation`) use the same folder names, so everything about flows is in `*/Workflows/`.

## Diagnostics

- **One model.** Components report `Diagnostic`. A `ComponentDiagnostic` adds what every component problem has: the
  component type, the component's identity and, optionally, a path inside the file (JSON path or XPath). It replaces
  per-type wrappers such as `FlowDiagnostic`. The workspace keeps them in one list, so the validator and a language
  server read one place.
- **A code is a prefix and a number. The prefix belongs to whoever wrote the rule.** This repo's rules use one prefix
  per component type, so its codes show the type: `FLOW` for Workflow (FLOW001–FLOW011 keep their meaning), `ENT`,
  `FORM`, ... An extension claims its own prefix, such as `CONTOSO`, and can then report on any component type,
  including ours. The component type is also on the diagnostic, so tools filter on that and never parse codes. Checks
  that are not about one component type keep their `TX` families: `TXM` (Validation), `TXQ` (queries), `TXR`
  (platform-runtime).
- **Every rule has a descriptor**: code, title, default severity, optional help link. The registry rejects a descriptor
  whose code does not start with a prefix its owner claimed, a prefix two owners claim, and a prefix of this repo
  claimed by an extension.
- **A code keeps its meaning forever.** `docs/diagnostic-codes.shipped.txt` lists every released code and its default
  severity; a test fails when one disappears or changes.
- **Severity overrides per code in `.editorconfig`**: `talxis_diagnostic.FLOW005.severity = error | warning | none`,
  the same form as Roslyn's `dotnet_diagnostic.<id>.severity`, so build, txc and a language server read one file.

## Extensions

An extension is a class library that references `TALXIS.Platform.Metadata` (`netstandard2.0`). It adds rules and typed
views of SCF tables. It does not add component types: platform types come from Dataverse, SCF types from metadata.

```csharp
[assembly: ComponentExtension(typeof(ContosoExtension))]

public sealed class ContosoExtension : IComponentExtension
{
    public void Register(ComponentExtensionBuilder builder) => builder
        .ClaimPrefix("CONTOSO")
        .AddRecordView<Widget>()
        .AddRule(new WidgetEndpointMustBeHttps())
        .AddRule(new FlowMustHaveDescription());   // a rule on a platform type
}

[ScfTable("contoso_widget")]   // defined by the customer's own solution, like any SCF table
public sealed class Widget : ScfRecord
{
    public string? Endpoint => GetString("contoso_endpoint");
}

public sealed class WidgetEndpointMustBeHttps : ComponentRule<Widget>
{
    public override DiagnosticDescriptor Descriptor { get; } =
        new("CONTOSO001", "Widget endpoint must use HTTPS", DiagnosticSeverity.Error);

    public override void Check(Widget widget, ComponentRuleContext context)
    {
        if (widget.Endpoint is { } url && !url.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
            context.Report(widget, $"Widget '{widget.Name}' uses '{url}'.", path: "contoso_endpoint");
    }
}
```

- **Registration is explicit.** The assembly attribute only finds the entry point; nothing is found by scanning types.
- **This repo's rules are an extension too**, always loaded, so the public contract is enough for every rule we ship.
- **`ComponentRuleContext`** gives read-only access to the workspace, so a rule can look at other components.
- **Readers stay in this repo.** Records of any SCF table are read generically from the layout the metadata gives.

### Loading

Each host finds extensions its own way and loads them with one shared `ComponentExtensionLoader`:

- **Build SDK**: an MSBuild item `DataverseComponentExtension`, filled by a project reference
  (`<ProjectReference ... DataverseComponentExtension="true" ReferenceOutputAssembly="false" />`) or by a NuGet
  package's `build/.props`, and passed to `ValidateSolution`. That task already logs each result with its code, so
  `NoWarn` and `WarningsAsErrors` work for extension codes without change.
- **txc and a language server**: an option or the same items read from the project.

The loader gives each extension its own `AssemblyLoadContext` and shares `TALXIS.Platform.Metadata*` from the host, so
types match. It loads from a copy, so a reused MSBuild node does not lock the customer's DLL. An extension built against
an incompatible contract is refused with a diagnostic, not a `MissingMethodException`.

A `TALXIS.Platform.Metadata.Testing` package lets an extension test one rule against a record and check its prefixes and
codes.

## What enforces this

- `Microsoft.CodeAnalysis.PublicApiAnalyzers` on core, `Serialization.Xml` and `Validation`, as already on `Query`: the
  extension contract is public API, and a break must show in the diff.
- IDE0130 (namespace matches folder) in `.editorconfig`, with `EnforceCodeStyleInBuild`.
- The registry's checks on prefixes and descriptors, which also run for extensions when they load.
- Tests: every platform type we read has its folder, prefix and descriptors; the shipped codes file matches.

No custom analyzer is planned. Codes and prefixes are data that extensions register at run time, where an analyzer
cannot see them.

## Plan

Each step is its own PR.

1. Analyzers: `PublicApiAnalyzers` on the three packages and IDE0130. No behaviour change.
2. Folders and namespaces as in "Layout". Renames only.
3. `SolutionComponentType`, the registry per workspace, `ComponentDiagnostic`, descriptors, the shipped codes file;
   flows move onto them.
4. SCF types from solution metadata, `ScfRecord`, and validation asking the registry which type owns a file instead of
   `WorkspaceFiles.IsComponentDataFile` guessing from paths.
5. The extension contract and loader, the testing package, then `ValidateSolution` in tools-devkit-build (separate PR
   there).

## Open questions

1. **SCF definitions outside the workspace.** Records often ship without their table definition, and Microsoft's own
   SCF tables are defined in Microsoft's managed solutions. Options: report the records as belonging to an unknown SCF
   type and skip them (today's behaviour); read the definition from a referenced solution package; or ask an
   environment's `solutioncomponentdefinitions`. Typed views in this repo must not stand in for the definition.
2. **A tier without code.** Is an XSD or JSON Schema per SCF table, declared in the solution project, enough of one?
   Rules declared in configuration are not proposed.
3. **Severity configuration**: `.editorconfig` as above, or MSBuild properties.
4. **Scope of extensions**: rules and typed views only, or also custom readers and writers for SCF tables whose files
   are not standard records.
