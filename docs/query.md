# Query

The query packages work with stored queries (FetchXML in views, rules and filters) without running them: reading
them, checking them and analysing them. They are in **preview** and grow one piece at a time. This note records the
rules every piece follows. The public API itself is described by the XML documentation and tracked in each project's
`PublicAPI.*.txt`.

## Packages

```
TALXIS.Platform.Metadata                   core model: EntityMetadata, AttributeMetadata, SourceLocation, IEntityMetadataProvider
        ^
TALXIS.Platform.Metadata.Query             language-neutral pieces: QueryDiagnostic and the TXQ code registry
        ^
TALXIS.Platform.Metadata.Query.FetchXml    FetchXML: FetchXmlDocument reads text or an XElement into read-only views
```

- **Reuse the core model.** Query code uses the core's table, column, relationship and position types, and looks
  tables up through the core's `IEntityMetadataProvider`. When it needs more, the core gains it.
- Dependencies point down only, and each package references nothing outside this repository and the base library,
  which `FetchXmlDocumentTests.QueryPackages_ReferenceOnlyTheBaseLibraryAndThisRepository` checks.
- Query evaluation and record matching live in TALXIS/platform-runtime, which builds on these packages.

## Reading FetchXML

`FetchXmlDocument.Parse` reads text; `FetchXmlDocument.FromElement` reads a `<fetch>` element that is already loaded,
keeping its line information. Either way the result is:

- a **kind**: WellFormed, Templated (well-formed, with placeholders such as quick find's `{0}`), Malformed or Empty;
- read-only **views** of the elements and attributes as written, each with the file, line and column where it starts;
- every problem as a **diagnostic**. Reading never throws on bad input.

Positions point into the file the query came from: pass the file path, and for text read out of a larger file,
the line and column where the text starts. Positions mark where an element or attribute starts; they are not ranges.

Reading is safe for untrusted text. Document type definitions are refused, so entities never expand and nothing
outside the text is loaded. Text longer than one million characters or nested more than 256 levels deep is not read,
because loading XML takes time that grows with the square of its depth. Both limits are options.

The views describe XML, not FetchXML: whether an element, attribute, operator or value is valid FetchXML is checked
separately.

## Diagnostics

Every finding is a `QueryDiagnostic` with a stable code, a severity (Error, Warning, Info), a category and an optional
`SourceLocation`. Codes use the `TXQ` prefix (`TXR` belongs to platform-runtime and `TXM` to
`TALXIS.Platform.Metadata.Validation`). A code keeps its meaning forever and is registered in `QueryDiagnosticCodes`.

| Codes | Reported by |
|---|---|
| TXQ001–019 | reading a FetchXML document |
| TXQ020–099 | checking FetchXML vocabulary: elements, attributes, enum values, operator names |
| TXQ100–149 | binding FetchXML to the query model |
| TXQ150–199 | semantic checks |
| TXQ200–299 | profile checks: what a given engine supports |
| TXQ300–399 | checks against table and column metadata |
| TXQ600–619 | rewriting a query for a server-side check |

## Runs in the plug-in sandbox

The query packages target `netstandard2.0` and `net462`, the framework of the Dataverse plug-in sandbox, and must
behave the same everywhere they run. The build enforces it:

| Rule | Enforced by |
|---|---|
| No dynamic code, file or network I/O, ambient clock or time zone, culture-sensitive string APIs, Regex without a timeout, random numbers, generated ids or threads of their own | `src/TALXIS.Platform.Metadata.Query/BannedSymbols.txt`, shared by every query project (RS0030 is an error) |
| Every public API change is deliberate | `PublicAPI.Shipped.txt` / `PublicAPI.Unshipped.txt` (RS0016 and RS0017 are errors) |
| No package dependencies | every `PackageReference` in the projects is `PrivateAssets="all"` |

## Conventions

- Invalid input produces a result or a diagnostic, not an exception. Exceptions are for programming errors such as a
  null argument.
- Types are sealed and read-only unless they are options; enums only ever gain values.
- The packages ship with the regular releases of this repository, versioned together with the other packages.
