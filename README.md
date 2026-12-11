# TALXIS Platform Metadata

The Dataverse solution framework as a library, on your own machine.

A Dataverse solution is a set of declarative facts: entities, attributes, forms, views, app modules, security roles,
plug-in steps. This library reads those facts from the source files in source control, checks them and writes them
back. It needs no environment, no sign-in and no network. It is the kernel shared by the
[TALXIS CLI](https://github.com/TALXIS/cli), the [build SDK](https://github.com/TALXIS/sdk) and the
[templates](https://github.com/TALXIS/templates).

- Local: works on unpacked solution folders, offline
- Exact: an unchanged solution is written back without a diff; the known exceptions are in
  [docs/gaps.md](docs/gaps.md#solutionpackager-format)
- Small: the core package depends on no other nupkg
- Checkable: every problem is a diagnostic with a file, a line and a column
- Open: MIT. The direction is to make component types, validation rules and formats extension points

Written for people who would rather read a diff than click through the Power Apps maker portal, and for the coding
agents that work beside them.

## What it reads

```
src/Solutions.Sales/
  Other/Solution.xml                  solution manifest, publisher, root components
  Other/Relationships/*.xml           relationships
  Entities/acme_order/Entity.xml      entity and its attributes
  Entities/acme_order/FormXml/        forms
  Entities/acme_order/SavedQueries/   views, with their FetchXML checked
  OptionSets/                         global option sets
  AppModules/, AppModuleSiteMaps/     apps and navigation
  Roles/                              security roles
  PluginAssemblies/, SdkMessageProcessingSteps/
  Workflows/                          classic workflows and cloud flows
  WebResources/
  (anything else)                     kept as it is and written back untouched
```

## Try it

Check a solution from the command line:

```bash
dotnet tool install --global TALXIS.CLI
txc workspace validate src/Solutions.Sales
```

Or from code:

```bash
dotnet add package TALXIS.Platform.Metadata.Validation
```

```csharp
using TALXIS.Platform.Metadata.Validation;

var report = new WorkspaceValidator().ValidateDirectory("src/Solutions.Sales");

foreach (var result in report.Results)
{
    Console.WriteLine($"{result.Severity}: {result.FilePath}({result.Line},{result.Column}) {result.Message}");
}
```

Load a solution, look at it, write it back. More examples, with several solutions and solution layers, are in
[docs/usage.md](docs/usage.md):

```csharp
using TALXIS.Platform.Metadata.Serialization.Xml;

var workspace = new XmlWorkspaceReader().Load("src/Solutions.Sales");

Console.WriteLine($"Entities: {workspace.Entities.Count}");

new XmlWorkspaceWriter().WriteSolution(workspace, workspace.Solutions[0].UniqueName, "artifacts/Solutions.Sales");
```

## What it does

| Area | Capability |
| --- | --- |
| Metadata | Entities, attributes, relationships, option sets, forms, views, app modules, sitemaps, security roles, plug-in registrations, classic workflows and cloud flows, each as a C# class |
| Solutions | Solution manifests, publishers, root components, several solutions in one workspace, solution layers |
| Reading and writing | SolutionPackager folders, with unknown content preserved |
| Validation | XML documents against their XML schemas, the JSON of cloud flows, FetchXML in views, duplicate GUIDs, solution manifests, relationships |
| Data packages | The Configuration Migration tool's data files: read, write, build from metadata, validate against metadata |

## Where it is going

The same kernel, extended until a whole workload can be understood and run without an environment.

| Step | Result |
| --- | --- |
| Whole workload in the workspace | The solutions being built and everything they depend on, layered as an environment would hold them |
| Feedback on edit | A language server that reports what an edit broke within a second |
| Local environment | Solutions imported, served and tested on one machine |
| One workload on every channel | The same business rules for a front end, an API caller and an agent |

The design is in [docs/direction.md](docs/direction.md), [docs/architecture.md](docs/architecture.md) and
[docs/effective-metadata.md](docs/effective-metadata.md). The order of work is in
[docs/roadmap.md](docs/roadmap.md). What the code does not do yet is in [docs/gaps.md](docs/gaps.md), and where it
differs from Dataverse in [docs/conformance.md](docs/conformance.md).

## Nupkgs

| Nupkg | Purpose |
| --- | --- |
| `TALXIS.Platform.Metadata` | The metadata in memory: component instances, solutions, solution layers. Depends on no other nupkg |
| `TALXIS.Platform.Metadata.Serialization.Xml` | Reader and writer for SolutionPackager folders |
| `TALXIS.Platform.Metadata.Validation` | XML schema and consistency checks |
| `TALXIS.Platform.Metadata.DataMigration` | Data packages; for tools only ([docs](docs/data-migration.md)) |
| `TALXIS.Platform.Metadata.Query` | FetchXML reading and checking, without running it ([docs](docs/query.md)) |
| `TALXIS.Platform.Metadata.Packaging` | Pack and unpack through SolutionPackager |

Add only the nupkgs you need. The core package depends on no Dataverse SDK, no HTTP or SQL library and no nupkg of
the backend.

| Used by | For |
| --- | --- |
| [TALXIS CLI](https://github.com/TALXIS/cli) | Workspace validation, component instance scaffolding, language server |
| [Build SDK](https://github.com/TALXIS/sdk) | Build-time validation, packaging checks, solution version stamping |
| [Templates](https://github.com/TALXIS/templates) | Changes to a workspace made by template post-actions. Scaffolding is to move into this repository |

The nupkgs target `netstandard2.0`. The core package and `TALXIS.Platform.Metadata.Query` also target `net462` for the
Dataverse plug-in sandbox. `TALXIS.Platform.Metadata.Packaging` targets `net10.0`.

## Contributing

Read [docs/direction.md](docs/direction.md) and [docs/code-rules.md](docs/code-rules.md) first, then
[CONTRIBUTING.md](CONTRIBUTING.md).

## License

[MIT](LICENSE)
