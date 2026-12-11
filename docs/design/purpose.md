# Purpose

Why the kernel exists, who uses it, and where it will end up.

<!-- K003 -->
- Local: works on unpacked solution folders, offline

<!-- K004 -->
- Exact: an unchanged solution is written back without a diff; the known exceptions are in
  [docs/gaps.md](../gaps.md#solutionpackager-format)

<!-- K008 -->
Written for people who would rather read a diff than click through the Power Apps maker portal, and for the coding
agents that work beside them.

<!-- K048 -->
The repository implements the solution framework as a library: what component types and their component instances
mean, how solutions layer and depend on each other, and how solution metadata adds configured component types. The
library needs no environment. The solution framework is that of Microsoft Dataverse, which the design follows and
whose behavior is the specification ([principle 2](principles.md#2-dataverse-behavior)).

<!-- K049 -->
Measure of success: given a workspace, the kernel reports what the whole workload amounts to, what is wrong with it
and what a change would do, within one second and without a network.

<!-- K050 -->
Component instances, of component types such as entities, attributes, forms, views, app modules, security roles and
plug-in registrations, describe a business workload in far less code than writing it by hand. A component instance is a
few declarative facts: the runtime supplies the behavior, tools check the facts without running anything, and every
tool reads them the same way. Hand-written code has to be understood, secured, upgraded and kept working line by line;
a coding agent that works in component instances produces less of it, and a machine can verify the result. This
repository exists to make working in component instances the fastest and the best-checked route.

<!-- K051 -->
By default only an environment fully understands a solution, so incorrect metadata is found only when the solution is
imported. Developers and agents need that verification where the edit happens; other back-end platforms provide it as a
local stack or an emulator. An open, shared implementation of the solution framework keeps builds, command lines, front
ends and runtimes in agreement, independent of one tool, file layout or runtime, and keeps solutions usable wherever a
compatible runtime exists.

<!-- K054 -->
## Capabilities

Each capability is usable without the others.

<!-- K055 K056 K057 K058 K060 K061 K062 K063 K064 K065 -->
| Capability | Description |
|---|---|
| Whole workload from source files | A workspace with the solutions being built and every solution they depend on, read, checked and changed without an environment |
| Feedback on edit | Within one second of a file change, a language server tells an editor or an agent what is wrong. The language server also offers the kernel's workspace edits |
| Metadata API | The REST API Dataverse exposes for metadata, answered by the kernel from source files, a live environment or both. The code that answers it is small enough to compile to WebAssembly for a browser or the edge, and can otherwise be used as small separate libraries |
| Local environment | A process that imports solutions and PD packages through the same messages as a Dataverse environment, then answers the same metadata API. A deployment is rehearsed and tests run against it on one machine in seconds. The kernel supplies everything about solutions and metadata |
| Workload on every channel | One workload for a graphical front end, a conversation, an API and an agent. Its business rules are declared once and hold for every caller |
| Deployed metadata and user layers | The runtime enforces the deployed metadata for every user. Where the deployed metadata allows it, users adjust forms, views, navigation and commands in user layers they can reset and switch, without changing the workload for other users |
| Existing workloads | A workload loads into a workspace from its repository, or from a live environment if it was never kept in source control, the same way. An agent then explains the workload's behavior, finds what a change affects and proposes a fix, with no environment provisioned |
| State comparison | Any two states of a workload (working tree, commit, solution nupkg, environment) compared by component instance. Only the difference is delivered to an environment |
| Typed code | C# and TypeScript types generated from the effective metadata, so that a compiler checks imperative code (plug-ins, scripts, controls, tests) against the effective metadata, without an environment |
| Open meta model | Concepts the built-in component types lack, such as declarative business rules, and formats other than the SolutionPackager folder layout |

<!-- K068 -->
A library for a neighboring concern, such as data packages or FetchXML, may live in this repository as long as the
kernel does not depend on the library and the library can move out without a change to the kernel.

<!-- K643 -->
9. given the repository of an existing workload and the description of a defect, the agent finds the component instance,
   is told why it has the value it has and which solution sets it, sees what the fix would affect, makes the change and
   validates it
