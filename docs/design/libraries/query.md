# Query library

The rules every part of the query library follows when it reads, checks and rewrites FetchXML and OData queries.

<!-- K712 -->
`TALXIS.Platform.Metadata.Query` works with stored queries (FetchXML in views, rules and filters) without running
them: reading them, checking them and analysing them. It grows one piece at a time. This note records the rules every
piece follows. The public API itself is described by the XML documentation and tracked in
`src/TALXIS.Platform.Metadata.Query/PublicAPI.*.txt`.

## Example

## How it works

<!-- K720 -->
Positions are lines and columns of the text or XML element read, with the file path passed in options. Positions mark where
an XML element or XML attribute starts; they are not ranges. Where a query sits inside a larger file, such as a CDATA section
of a view, is the file format's business: `TALXIS.Platform.Metadata.Serialization.Xml` reads what a saved query's
`<fetchxml>` holds and maps positions in it back to the file.

<!-- K722 -->
The views describe XML, not FetchXML: whether an XML element, XML attribute, operator or value is valid FetchXML is checked
separately.

<!-- K723 -->
`FetchXmlSyntaxValidator.Validate` checks a read document against the FetchXML vocabulary and reports every problem
with a code from `FetchXmlDiagnosticCodes`:

- each XML element is an XML element of FetchXML in a place it is allowed, and `<fetch>` has exactly one `<entity>`;
- each XML attribute is defined for its XML element, and the XML attributes an XML element needs are there: `name` on
  `<entity>`, `<link-entity>` and `<attribute>`; `operator` and the column or aggregate it tests (`attribute`, `column`
  or `alias`) on `<condition>`; the column or aggregate it sorts by (`attribute` or `alias`) on `<order>`;
- values are one of the allowed choices (`link-type`, filter `type`, aggregates, date grouping, booleans as `true`,
  `false`, `1` or `0`), whole numbers (`count`, `page`, `top`, `aggregatelimit`), or a condition operator;
- only `<value>` contains text; a finding about other text points at its first character and quotes it.

## Rules

<!-- K714 -->
- **Reuse the core package.** Query code uses the core's table, column, relationship, position and diagnostic C# types,
  and looks tables up through the core's `IEntityMetadataProvider`. When it needs more, the core gains it.

<!-- K715 -->
- **One namespace per language, one language-neutral namespace.** Anything every language needs goes into `.Query`,
  not into a language's namespace, and language code never depends on another language.

<!-- K716 -->
- **One nupkg while the languages need only the base library.** FetchXML is how Dataverse stores queries, so nearly
  every consumer needs it. A language that needs a third-party library, such as a SQL or OData parser, gets its own
  nupkg so FetchXML users don't carry that library.

<!-- K717 -->
- The nupkg references only the core and the base library, which
  `FetchXmlDocumentTests.QueryPackage_ReferencesOnlyTheBaseLibraryAndTheMetadataCore` checks.

<!-- K718 -->
- The same nupkg serves design time (build validation, tools, an editor) and run time (TALXIS/backend
  evaluating stored rules, including in the plug-in sandbox). Nothing in it assumes a file system or a build.

<!-- K719 -->
Reading never throws on bad input.

<!-- K721 -->
Reading is safe for untrusted text. DTDs are refused, so entities never expand and nothing
outside the text is loaded. Text longer than one million characters or nested more than 256 levels deep is not read,
because loading XML takes time that grows with the square of its depth. Both limits are options.

<!-- K729 -->
- **Codes are language-neutral.** A problem any query language can have gets one code in `QueryDiagnosticCodes`, and
  every language reports it with that code: invalid syntax (TXQ001), empty (TXQ002), over a limit (TXQ003), not
  supported (TXQ004). The message says what exactly is wrong. A problem that exists in only one language gets a code
  registered in that language's namespace.

<!-- K730 -->
- **No exceptions for bad queries.** Reading and checking return diagnostics. A caller that has to fail, such as an
  API, decides that at its own boundary.

<!-- K731 -->
| Codes | Problems |
|---|---|
| TXQ001–019 | reading a query: syntax, empty, limits, unsupported constructs (shared) |
| TXQ020–099 | a language's vocabulary; FetchXML uses TXQ020–026 (`FetchXmlDiagnosticCodes`) |
| TXQ100–149 | mapping FetchXML to the query model |
| TXQ150–199 | semantic checks |
| TXQ200–299 | profile checks: what a given engine supports |
| TXQ300–399 | checks against table and column metadata |
| TXQ600–619 | rewriting a query for a server-side check |

<!-- K732 -->
### Runs in the plug-in sandbox

The nupkg targets `netstandard2.0` and `net462`, the framework of the Dataverse plug-in sandbox, and must
behave the same everywhere it runs. The build enforces it:

<!-- K734 -->
- **"Attribute" means two things in FetchXML.** Code and docs say **XML attribute** for markup such as `name="account"`
  (`FetchXmlAttribute`, `FetchXmlElement.Attributes`, the `…XmlAttribute` codes) and **column** for a Dataverse
  attribute, as the core package's `AttributeMetadata` is. FetchXML's own names keep the old word: the `<attribute>`
  XML element selects a column, and the `attribute` XML attribute of `<condition>` and `<order>` names one.

## How Dataverse does it

<!-- K724 -->
The vocabulary is the FetchXML reference on Microsoft Learn plus the XML attributes Dataverse writes into saved views
(such as `build`, `addedby` and `uiname`), so queries Dataverse accepts or exports pass. Names and values are case-sensitive,
as in XML. Values with placeholders such as `{0}` are not checked. Table and column names need metadata and are
checked later (TXQ300–399). The operator names live in the vocabulary until the operator catalogue takes them over.

## Acceptance

## Related
