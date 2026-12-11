# Solution nupkgs

How a solution travels between repositories as a nupkg, and what a consumer gets from it.

<!-- K249 -->
### Solution nupkgs

A solution nupkg carries one solution: its identity and solution version, the solutions it depends on, and its content.
With every dependency available as a solution nupkg, the kernel loads and checks the whole workload from the NuGet
cache, offline.

## Example

## How it works

<!-- K250 -->
| Kind | Content | Use |
|---|---|---|
| Full solution nupkg | The solution as it is deployed | A dependency to check against, and the thing to install |
| Reference solution nupkg | Only the metadata needed to resolve and check references against the solution, as a reference assembly holds signatures without code | Never installed. Brings in Dataverse's own solutions and third-party solutions that cannot be redistributed |

## Rules

<!-- K245 -->
- DO declare the dependencies of a solution nupkg in the nupkg. The resolved graph stops at a solution nupkg that omits
  them

## How Dataverse does it

## Acceptance

## Related
