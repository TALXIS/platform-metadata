# Principles

The stances that decide a design question anywhere in the kernel. A principle that concerns one feature lives in that
feature's topic.

<!-- K029 -->
- DO move work that belongs on the other side of a seam of `docs/platform/overview.md` (a command, a template, a process, data
  storage, rendering) to the repository that owns it

<!-- K030 -->
- DO back a claim about how Dataverse orders or merges solution layers, imports solutions or validates them with
  Dataverse's documentation or a fixture recorded from a Dataverse environment. A behavior without either goes into
  `docs/conformance.md` as observed or assumed before code depends on it

<!-- K070 -->
- DO extend a seam when a change needs something across it
- DO NOT work around a seam

<!-- K071 -->
## 1. Metadata and formats

The metadata holds identity, names, labels, attribute types and references between component instances. A file layout
is a serialization of the metadata. The SolutionPackager folder is one such format; others are expected.

<!-- K072 -->
- DO keep everything that other component instances and tools rely on in the metadata, not only in a file

<!-- K075 -->
- DO NOT implement a feature by patching XML, read a file where the loaded metadata has the data, or support reading
  the component instances of a component type without supporting their creation

<!-- K077 -->
## 2. Dataverse behavior

Dataverse's behavior is the specification for layering, merging, dependencies, import, upgrade and uninstall.

<!-- K080 -->
- DO base the kernel's behavior on evidence: Dataverse's documentation, or a fixture recorded from a Dataverse
  environment through its public API

<!-- K081 -->
- DO state a behavior that has neither as observed or assumed ([conformance.md](README.md)), build on it, and
  replace the assumption with a fixture. A behavior that is not written down is invented a second time

<!-- K082 -->
- DO mark a rule of the kernel that is not Dataverse's as the kernel's own

<!-- K084 -->
- DO go beyond Dataverse by addition only. A solution that uses an addition still imports into Dataverse and behaves
  there as Dataverse treats it

<!-- K085 -->
- DO NOT design kernel rules for what Dataverse defines, or contradict Dataverse for input it accepts

<!-- K107 -->
- DO add support for another runtime as an addition, without a breaking change

<!-- K108 -->
- DO NOT identify a component type by its Dataverse component type code, or put Dataverse facts in the core package,
  in validation rules or in merging

<!-- K109 -->
- DO treat Dataverse's formats and wire shapes the same way as Dataverse facts. The repositories exchange metadata in
  them today, and they are supported in full, in the format packages and the API packages. A format or an API that
  TALXIS controls is one more format package or API package over the same metadata

<!-- K140 -->
## 10. Nupkg and repository responsibilities

The solution framework stays apart from everything that uses it: a build SDK orchestrates a build, a template pack
holds content, a command line tool hosts commands.

<!-- K143 -->
- DO add to the kernel what a consumer needs and the kernel lacks

<!-- K144 -->
- DO NOT store business data, run business logic or render UI in the kernel

<!-- K146 -->
- DO NOT hold knowledge of the solution framework or of a file layout in a consumer, or parse or patch a solution
  there

<!-- K147 -->
- DO NOT widen this repository because code was convenient to write in it

<!-- K150 -->
## 11. Use by agents

The same tools serve building a new workload and changing one that has run for years, where an agent in a container
reads the workload, finds the cause of a reported defect and proposes a change.

<!-- K151 -->
- DO make every check runnable offline, in a process that starts fast or stays warm

<!-- K153 -->
- DO make output deterministic and machine-readable

<!-- K154 -->
- DO let an agent find out from the tools themselves what exists and what it can do

<!-- K155 -->
- DO answer what an agent would otherwise ask an environment: why a property of a component instance has its value
  and which solution sets it, what uses a component instance, and what differs between two states of a workload, such
  as two commits, or the source files and an environment

<!-- K156 -->
- DO NOT require an environment for a check that the metadata can decide

<!-- K157 -->
- DO NOT leave to an import an error the kernel has the facts to catch

<!-- K158 -->
- DO NOT leave an answer only in a person's memory of the workload

<!-- K279 -->
A detail that Microsoft does not document is stated in [conformance.md](README.md) as observed or assumed, and the
design builds on it. A fixture recorded from an environment then confirms or corrects it.

<!-- K385 -->
- DO build on an assumed behavior and say that it is assumed
- DO record a fixture from an environment for it, in both directions where a difference is involved. Where the fixture
  disagrees, the fixture wins

<!-- K414 -->
- DO ask the kernel for what a consumer needs from the metadata. What the kernel lacks is added to the kernel; the
  consumer does not derive it from the source files

<!-- K415 -->
- DO NOT parse or patch solution files outside the kernel. The kernel publishes its analyzers as a nupkg, so that a
  build SDK, a command line tool or a template pack can hold itself to this rule

<!-- K452 -->
- DO add a row before writing code for a behavior that has none

<!-- K453 -->
- DO give every row its evidence. An open row says what is not known and has no evidence

<!-- K454 -->
- DO state a behavior that the documentation does not cover, as observed or as assumed, rather than leave it out. Open
  is for what is not known

<!-- K455 -->
- DO record a fixture from a Dataverse environment for an observed or assumed row before much code is built on the
  row. Where the fixture disagrees with the row, the fixture wins and the row changes

<!-- K456 -->
- DO NOT mark a row proven on a test written by hand. A proven row names its fixture

<!-- K458 -->
## Evidence

| Evidence | Meaning |
|---|---|
| A linked documentation page | Dataverse's documentation says so |
| Entity reference | The entity reference in Dataverse's documentation names the attribute and its values |
| Observed | Seen in a Dataverse environment or in a solution exported from one. Not documented |
| Assumed | Not documented and not yet shown by a fixture. Held to be true and built on |
| Design | The kernel decides |
