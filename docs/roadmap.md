<!-- K600 -->
# Roadmap

This document lists the milestones by which the [direction](design/README.md) is reached, in order: what each adds, the
principles it proves and its exit criteria. It also holds the budgets. It carries no dates and no status. What each
milestone still lacks is in [gaps.md](gaps.md); work in flight is in the issue tracker.

<!-- K601 -->
- DO reach every milestone through a thin slice first: one entity, one form and one view through the whole path, then
  wider

<!-- K602 -->
Milestones 1 to 4 build on each other. Milestones 5 to 9 are ordered by what they depend on and can overlap.

<!-- K603 -->
## 1. Metadata without files

The metadata needs no folder to come from and no document to be written from. Proves principles 1, 4 and 5.

Exit criteria:

<!-- K610 -->
## 2. Whole-workload workspace

A workspace holds the solutions being built and everything they depend on, layered the way an environment would hold
them. Proves principles 2, 3, 4 and 6.

<!-- K612 -->
Exit criteria, offline except where an environment is the metadata source:

<!-- K621 -->
## 3. Feedback on edit

A language server over the kernel. It is the first process host that runs the whole path from a change to its
consequences, and this is the milestone at which that path has to meet its budget. Proves principles 9 and 11.

Exit criteria:

<!-- K632 -->
## 4. Offline loop

A workload is built or changed, checked, run and clicked through on one machine with no network.

<!-- K634 -->
Exit criteria, in a container with no network. Criteria 4 to 7 are met together with milestones 1 and 2 of
the backend, which supplies the process and the data API; the kernel supplies the API packages they use.

<!-- K644 -->
## 5. Solution lifecycle

What happens to a workload over time, reproduced faithfully. Proves principle 2 in full.

Exit criteria:

<!-- K651 -->
## 6. Metadata as a service

Exit criteria:

<!-- K655 -->
## 7. Workload contract

Proves principles 6 and 7.

Exit criteria:

<!-- K660 -->
## 8. Deployed metadata and user layers

Proves principle 8.

Exit criteria:

<!-- K665 -->
## 9. Additional formats and runtimes

Proves principles 1 and 5 in full.

<!-- K007 -->
- Open: MIT. The direction is to make component types, validation rules and formats extension points

<!-- K014 -->
## Where it is going

The same kernel, extended until a whole workload can be understood and run without an environment.

| Step | Result |
| --- | --- |
| Whole workload in the workspace | The solutions being built and everything they depend on, layered as an environment would hold them |
| Feedback on edit | A language server that reports what an edit broke within a second |
| Local environment | Solutions imported, served and tested on one machine |
| One workload on every channel | The same business rules for a front end, an API caller and an agent |
