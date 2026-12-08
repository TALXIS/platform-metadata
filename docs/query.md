# Query

`TALXIS.Platform.Metadata.Query` works with stored queries (FetchXML in views, rules and filters) without running
them: reading them, checking them and analysing them. It grows one piece at a time. This note records the rules every
piece follows. The public API itself is described by the XML documentation and tracked in
`src/TALXIS.Platform.Metadata.Query/PublicAPI.*.txt`.

## Layout

```
TALXIS.Platform.Metadata                   core model: EntityMetadata, AttributeMetadata, SourceLocation, Diagnostic,
                                           IEntityMetadataProvider
TALXIS.Platform.Metadata.Query (package)
├── namespace ….Query                      language-neutral: the TXQ codes every query language shares
└── namespace ….Query.FetchXml             FetchXML: FetchXmlDocument reads text or an XElement into read-only views;
                                           FetchXmlSyntaxValidator checks that they use only FetchXML
```

- **Reuse the core model.** Query code uses the core's table, column, relationship, position and diagnostic types,
  and looks tables up through the core's `IEntityMetadataProvider`. When it needs more, the core gains it.
- **One namespace per language, one language-neutral namespace.** Anything every language needs goes into `.Query`,
  not into a language's namespace, and language code never depends on another language.
- **One package while the languages need only the base library.** FetchXML is how Dataverse stores queries, so nearly
  every consumer needs it. A language that needs a third-party library, such as a SQL or OData parser, gets its own
  package so FetchXML users don't carry that library.
- The package references only the core and the base library, which
  `FetchXmlDocumentTests.QueryPackage_ReferencesOnlyTheBaseLibraryAndTheMetadataCore` checks.
- The same package serves design time (build validation, tools, an editor) and run time (TALXIS/platform-runtime
  evaluating stored rules, including in the plug-in sandbox). Nothing in it assumes a file system or a build.

## Reading FetchXML

`FetchXmlDocument.Parse` reads text; `FetchXmlDocument.FromElement` reads a `<fetch>` element that is already loaded,
keeping its line information. Either way the result is:

- a **kind**: WellFormed, Templated (well-formed, with placeholders such as quick find's `{0}`), Malformed or Empty;
- read-only **views** of the elements and XML attributes as written, each with the file, line and column where it starts;
- every problem as a **diagnostic**. Reading never throws on bad input.

Positions are lines and columns of the text or element read, with the file path passed in options. Positions mark where
an element or XML attribute starts; they are not ranges. Where a query sits inside a larger file, such as a CDATA section
of a view, is the file format's business: `TALXIS.Platform.Metadata.Serialization.Xml` reads what a saved query's
`<fetchxml>` holds and maps positions in it back to the file.

Reading is safe for untrusted text. Document type definitions are refused, so entities never expand and nothing
outside the text is loaded. Text longer than one million characters or nested more than 256 levels deep is not read,
because loading XML takes time that grows with the square of its depth. Both limits are options.

The views describe XML, not FetchXML: whether an element, XML attribute, operator or value is valid FetchXML is checked
separately.

## Checking FetchXML

`FetchXmlSyntaxValidator.Validate` checks a read document against the FetchXML vocabulary and reports every problem
with a code from `FetchXmlDiagnosticCodes`:

- each element is a FetchXML element in a place it is allowed, and `<fetch>` has exactly one `<entity>`;
- each XML attribute is defined for its element, and the XML attributes an element needs are there: `name` on
  `<entity>`, `<link-entity>` and `<attribute>`; `operator` and the column or aggregate it tests (`attribute`, `column`
  or `alias`) on `<condition>`; the column or aggregate it sorts by (`attribute` or `alias`) on `<order>`;
- values are one of the allowed choices (`link-type`, filter `type`, aggregates, date grouping, booleans as `true`,
  `false`, `1` or `0`), whole numbers (`count`, `page`, `top`, `aggregatelimit`), or a condition operator;
- only `<value>` contains text; a finding about other text points at its first character and quotes it.

The vocabulary is the FetchXML reference on Microsoft Learn plus the XML attributes Dataverse writes into saved views
(such as `build`, `addedby` and `uiname`), so queries Dataverse accepts or exports pass. Names and values are case-sensitive,
as in XML. Values with placeholders such as `{0}` are not checked. Table and column names need metadata and are
checked later (TXQ300–399). The operator names live in the vocabulary until the operator catalogue takes them over.

Workspace validation runs both steps on every saved query (`SavedQueryValidator`, stage `Query`), in any of the forms a
view file holds the query in: nested markup, CDATA sections or escaped text. A `<fetchxml>` holds one FetchXML document,
so text or a second element next to a nested `<fetch>` is TXQ001. Findings point at the line and column in the view
file, mapped through each CDATA section on its own; in escaped text a column is off by the characters the escapes
before it add. `SavedQuery.xsd` accepts any content in `<fetchxml>`: this check is the only one that reads it, so each
mistake is reported once. A CMT data schema's filter gets the same checks with the same codes, as warnings, because CMT
uses the filter only when exporting data.

## Diagnostics

Problems are reported with the core `Diagnostic`: a stable code, a severity (Error or Warning), a message and an
optional `SourceLocation`. At design time the location points into a solution file; at run time, for a query stored in
a record, it points into the query text and the file path is empty. Workspace validation reports them as
`ValidationResult`s with the diagnostic's code.

- **Callers decide from the code, never the message.** Codes use the `TXQ` prefix (`TXR` belongs to platform-runtime
  and `TXM` to `TALXIS.Platform.Metadata.Validation`) and keep their meaning forever.
- **Codes are language-neutral.** A problem any query language can have gets one code in `QueryDiagnosticCodes`, and
  every language reports it with that code: invalid syntax (TXQ001), empty (TXQ002), over a limit (TXQ003), not
  supported (TXQ004). The message says what exactly is wrong. A problem that exists in only one language gets a code
  registered in that language's namespace.
- **No exceptions for bad queries.** Reading and checking return diagnostics. A caller that has to fail, such as an
  API, decides that at its own boundary.

| Codes | Problems |
|---|---|
| TXQ001–019 | reading a query: syntax, empty, limits, unsupported constructs (shared) |
| TXQ020–099 | a language's vocabulary; FetchXML uses TXQ020–026 (`FetchXmlDiagnosticCodes`) |
| TXQ100–149 | binding FetchXML to the query model |
| TXQ150–199 | semantic checks |
| TXQ200–299 | profile checks: what a given engine supports |
| TXQ300–399 | checks against table and column metadata |
| TXQ600–619 | rewriting a query for a server-side check |

## Runs in the plug-in sandbox

The package targets `netstandard2.0` and `net462`, the framework of the Dataverse plug-in sandbox, and must
behave the same everywhere it runs. The build enforces it:

| Rule | Enforced by |
|---|---|
| No dynamic code, file or network I/O, ambient clock or time zone, culture-sensitive string APIs, Regex without a timeout, random numbers, generated ids or threads of their own | `src/TALXIS.Platform.Metadata.Query/BannedSymbols.txt` (RS0030 is an error) |
| Every public API change is deliberate | `PublicAPI.Shipped.txt` / `PublicAPI.Unshipped.txt` (RS0016 and RS0017 are errors) |
| No package dependencies | every `PackageReference` in the project is `PrivateAssets="all"` |

## Conventions

- **"Attribute" means two things in FetchXML.** Code and docs say **XML attribute** for markup such as `name="account"`
  (`FetchXmlAttribute`, `FetchXmlElement.Attributes`, the `…XmlAttribute` codes) and **column** for a Dataverse
  attribute, as the core model's `AttributeMetadata` is. FetchXML's own names keep the old word: the `<attribute>`
  element selects a column, and the `attribute` XML attribute of `<condition>` and `<order>` names one.
- Invalid input produces a result or a diagnostic, not an exception. Exceptions are for programming errors such as a
  null argument.
- Types are sealed and read-only unless they are options; enums only ever gain values.
- The package ships with the regular releases of this repository, versioned together with the other packages.
