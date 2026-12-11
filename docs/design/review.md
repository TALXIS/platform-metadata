# Review

What a review of a pull request in the kernel checks, beyond the procedure every TALXIS repository shares.

The shared procedure: [Reviewing a pull
request](https://github.com/TALXIS/metadata/blob/master/docs/platform/review.md).

<!-- K025 -->
If the change does not follow `docs/design/README.md` but a consumer is blocked without it, say so and name what will
replace the change

<!-- K110 -->
Test: the line of code under review is true on a runtime other than Dataverse. A line that is not belongs in the
Dataverse runtime profile or in a format package.

<!-- K149 -->
Test: work in the kernel lets code be deleted from its consumers.

<!-- K159 -->
## Review checklist

The description of a pull request states each of the following items that applies to the change. The last column
names the principles concerned.

<!-- K160 K161 K162 K163 K164 -->
| # | Subject | Statement | Principles |
|---|---|---|---|
| 1 | Milestone | The milestone of [roadmap.md](../roadmap.md) it serves; if none, the consumer blocked without it | |
| 2 | Meaning or bytes | Whether it puts a fact into the metadata or only moves text between files | 1 |
| 3 | Second metadata source, second format | Whether it works for metadata from a solution nupkg or a live environment, and for a format other than the SolutionPackager folder | 1, 4 |
| 4 | Evidence | The documentation, recorded fixture or conformance row for a claim about Dataverse's behavior | 2 |
| 5 | Whole workload | Whether it holds for a component instance from a solution the workspace depends on, and tells unknown from absent | 3 |
| 6 | Runtime | Whether anything specific to Dataverse is outside the runtime profile and the format packages | 5 |
| 7 | Every channel | Whether behavior it adds holds for a caller that never opens a form | 7 |
| 8 | User layers | Whether it assumes the same effective metadata for everyone or a fixed set of scopes | 8 |
| 9 | Core | Whether the core package gains a nupkg dependency, file access, reflection, static state or a member per component type | 6, 9 |
| 10 | Cost | Its effect on load time, on the time from a change to its diagnostics, and on the size of the core package | 9 |
| 11 | Seam | Whether it belongs on the other side of a seam | 10 |
| 12 | Consumers | The consumer code it lets be deleted; whether anything it adds already exists elsewhere | 10 |
| 13 | Check | What fails when a code rule or boundary it adds is broken | [code rules](../code-rules.md) |
| 14 | Breaking | Whether it breaks a consumer of the public API; the matching change for that consumer comes with it | |
| 15 | Agent | Whether an agent in an offline container can use it and check the result | 11 |
| 16 | Conformance and gaps | The rows of [conformance.md](README.md) and [gaps.md](../gaps.md) it changes, removes or adds | 2 |

<!-- K165 -->
A change that fixes a real problem for a consumer may be right although it answers "bytes" in item 2 or "only this
format" in item 3. The description of its pull request says so and names what will replace the change.
