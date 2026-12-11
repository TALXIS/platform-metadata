# Contributing across repositories

The rules that hold in every TALXIS repository: terms, diagnostic codes, the merge order, links between repositories,
and when documents change.

<!-- K025 -->
- DO answer in the pull request description the items of the review checklist in `docs/design/review.md` that apply.

<!-- K026 -->
- DO search before adding a helper, a C# type or a validation rule, and use or extend the one that exists. Writing
  again what exists is the most common defect in this repository

<!-- K027 -->
- DO NOT weaken a check to pass it: no suppressed diagnostics, no edits to banned symbol lists, baselines or analyzer
  configuration

<!-- K028 -->
- DO redesign the change when a check blocks it. If the check seems wrong, say so in the pull request and leave the
  check failing

<!-- K031 -->
- DO list a breaking change to a public API in the pull request, with the matching change for the consumers

<!-- K032 -->
- DO use synthetic test fixtures. The repository is public

<!-- K033 -->
- DO NOT put customer names, project codes or the content of customers' solutions in code, fixtures, issues, pull
  requests or commit messages

<!-- K034 -->
- DO NOT write into a design document what is implemented, in progress or planned for a date. Where the code stands
  against the design goes in `docs/conformance.md` and `docs/gaps.md`; how to use a nupkg as it is goes in
  `docs/usage.md` and the documents of single nupkgs; who works on what and when goes in issues

<!-- K036 -->
- DO update the design document in the same pull request as a change to the design

<!-- K047 -->
The terms in these documents have the meanings given in [glossary.md](glossary.md).

<!-- K083 -->
- DO use the names of Dataverse's SDK and Web API

<!-- K194 -->
- DO follow the names of Dataverse's SDK and Web API, so that the metadata projects onto those shapes without
  translation

<!-- K255 -->
- DO NOT reuse a diagnostic code or change its meaning

<!-- K401 -->
- DO NOT weaken a check to make a change pass ([Rule protection](#rule-protection))

<!-- K417 -->
## Names

- DO name a C# type, a member, a namespace, a folder and a nupkg after the term [glossary.md](glossary.md) gives for
  the concept, in its column "In code"

<!-- K418 -->
- DO follow Dataverse's SDK and Web API where they name the concept: `EntityMetadata`, `AttributeMetadata`,
  `OptionSetMetadata`, `RootComponent`

<!-- K419 -->
- DO NOT use a word of the table "Words never used alone" in a C# type name outside the identifiers that table
  allows. The analyzer in `eng/Analyzers` reports such a name as TXA001. `eng/GlossaryBaseline.txt` lists the C# type
  names that broke the rule when the rule was introduced; the baseline only shrinks, and TXA002 reports a line of it
  that no longer matches

<!-- K420 -->
- DO keep the documents to the same terms. The same analyzer reports a document that breaks them as TXA003

<!-- K432 -->
- DO keep a diagnostic code unique and within the range of the repository or extension that issues it

<!-- K433 -->
- DO keep the existing families of diagnostic codes: `TXM` for validation, `TXQ` for queries, `FLOW` for cloud flows,
  `TXA` for the analyzers of this repository. Other repositories own `TXB` (the backend), `TXF` (the frontend) and
  `TXC` (the command line); this repository issues none of them

<!-- K434 -->
- DO give an extension a prefix of its own

<!-- K435 -->
- DO assign a code number when the pull request that adds the code merges

<!-- K437 -->
- DO NOT change the meaning of a code, remove it or reuse it. Shipped codes are listed in a file of this repository,
  and removing or reusing one fails a test

<!-- K440 -->
## Rule protection

- DO NOT switch a check off to make it pass

<!-- K441 -->
- DO NOT suppress a diagnostic. `#pragma warning disable`, `SuppressMessage` and `NoWarn` are counted, and the count
  is itself a ratchet

<!-- K442 -->
- DO change banned symbol lists, analyzer configuration, baselines, the public API files and the analyzers only with
  a review by the maintainers of this repository

<!-- K443 -->
- DO redesign the change when a check blocks it; the check is probably right. If the check is wrong, say so in the
  pull request and leave it failing for the maintainers to decide

<!-- K444 -->
- DO add a new code rule together with its check, in the same change

<!-- K447 -->
- DO explain why in a comment. AVOID explaining what

<!-- K448 -->
- CONSIDER deleting code in preference to adding it

<!-- K457 -->
- DO refer to a row by its id (column Id) in issues, pull requests and tests. An id is not reused

<!-- K673 -->
- DO use a term in the sense given here, and its full form where a shorter one could be read two ways

<!-- K674 -->
- DO use the names of Dataverse's SDK and Web API: entity, attribute, record, option set. The names Dataverse's UI has
  used since 2020 (table, column, row, choice) are not used for these concepts

<!-- K675 -->
- DO name code after the term. The column "In code" gives the identifier or its stem

<!-- K676 -->
- DO add a term here before using a new word for a concept that already has one

<!-- K677 -->
- DO keep to the last two tables of this document. In the kernel, `dotnet build` enforces them: the analyzer in
  `eng/Analyzers` reports a C# type name that breaks them (TXA001) and a word in a document that breaks them (TXA003)

<!-- K728 -->
Codes use the `TXQ` prefix (`TXB` belongs to the backend and `TXM` to `TALXIS.Platform.Metadata.Validation`) and keep
their meaning forever.

<!-- K737 -->
- The nupkg ships with the regular releases of this repository, versioned together with the other nupkgs.

<!-- B017 -->
The documents describe the intended design. What exists is in the code; what is in progress is in the issue tracker.

<!-- B018 -->
- DO answer in the pull request description the items of the review checklist in `docs/direction.md` that apply

<!-- B022 -->
- DO search, here and in the kernel, before adding a helper, a C# type or a validation rule, and use or extend the one
  that exists

<!-- B023 -->
- DO NOT weaken a check to pass it: no suppressions, no edits to analyzer configuration or baselines

<!-- B024 -->
- DO redesign the change when a check blocks it. If the check seems wrong, say so in the pull request and leave the
  check failing

<!-- B025 -->
- DO NOT put customer names, project codes or solution content in code, fixtures, issues, pull requests or commit
  messages. Test fixtures are synthetic

<!-- B026 -->
- DO NOT write the status of work into the documents. The status of work goes in issues and pull requests

<!-- B027 -->
- DO update the design document in the same pull request as a change to the design

<!-- B028 -->
- DO use the terms of the kernel's [glossary](glossary.md), in
  prose and in the names of code. The kernel checks its own C# type names and documents against the glossary with an
  analyzer (TXA001 to TXA003); this repository uses the same analyzer once it has code

<!-- B029 -->
It adds what is particular to the backend to the
[direction](../design/README.md) of the kernel,
[TALXIS/metadata](https://github.com/TALXIS/metadata), which takes precedence over this document and is not repeated
here.

<!-- B032 -->
The terms follow the [glossary](glossary.md) of the kernel.

<!-- B093 -->
The code rules are the kernel's, enforced by the analyzers it publishes
([code rules](../code-rules.md)). In addition:

<!-- B094 -->
- DO give every diagnostic the backend reports a code with the prefix `TXB`

<!-- B193 -->
- DO reach every milestone through a thin slice first: one solution with one entity, through the whole path of a
  request, then wider

<!-- F005 -->
- DO use the terms of the kernel's [glossary](glossary.md), in prose
  and in the names of code. The lint rules of this repository hold the names of code to the glossary

<!-- F010 -->
The design follows Microsoft Dataverse and its own UI. These documents use Microsoft's names for its products in this
section, and wherever a format, a protocol or an identifier has to be exact.

<!-- F081 -->
- DO use the existing name for an existing thing in code and in the public API: the names of the code component
  contract, of the client API and of the reference platform's entities and messages. A new name needs a reason

<!-- F402 -->
- DO reach every milestone through a thin slice first: one entity with one form and one view, through every tier,
  then wider

<!-- F503 -->
- DO remove a row in the pull request that closes its gap. This document gets shorter

<!-- F504 -->
- DO add a row when the design gains something the code lacks

<!-- F505 -->
- DO say what the code does, naming the code that does it. `None` means there is no code

<!-- F506 -->
- DO NOT write here who works on a gap or when. That is in the issue tracker; an issue names the row

<!-- F507 -->
- DO refer to a row by its identifier. An identifier is not reused
