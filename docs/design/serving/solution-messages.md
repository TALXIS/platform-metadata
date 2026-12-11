# Solution messages

The requests that import, export and uninstall solutions, as Dataverse defines them, answered by an API package of the
kernel.

<!-- K364 -->
### Solution messages

The API package for solution messages answers Dataverse's messages for the life of a solution by applying solution
operations to the state of an environment:

- import, as an install, an update or a holding solution
- staging of a solution with `StageSolution`, to learn what it contains and what it is missing
- upgrade, in one step or as an import as a holding solution followed by `DeleteAndPromote`
- uninstall
- export of an unmanaged solution, as managed or unmanaged, written by the solution zip format
- publishing of customizations
- the dependency queries

## Example

## How it works

## Rules

<!-- K366 -->
- DO return results in Dataverse's shapes: an import job with a result for every component instance, the records
  of solutions and their component instances, and the history of solution operations

<!-- K367 -->
- DO refuse for the same causes as Dataverse: a missing dependency, a lower solution version than the one installed, a
  component instance that something else depends on

<!-- K368 -->
- DO use Dataverse's error code where Dataverse documents one

<!-- K369 -->
- DO process a PD package as a sequence of these messages in the order it states, each with the decision an environment
  makes about solution versions already installed

## How Dataverse does it

<!-- K365 -->
A message is a name, its parameters and its response, independent of the wire protocol. A process host binds the
messages to whatever protocol its callers speak. Dataverse offers each of these messages through its SOAP organization
service and through its Web API, and Dataverse's own .NET SDK client uses the organization service, so a process host
that wants existing tools to work needs both.

## Acceptance

<!-- K641 -->
7. a solution zip is imported into the local process through Dataverse's import message and uninstalled again, and
   the metadata API reports the result each time

<!-- K648 -->
- an unmanaged solution exported after its import has the same content as the solution that was imported

## Related
