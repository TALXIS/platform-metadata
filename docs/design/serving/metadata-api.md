# Metadata API

How the kernel answers Dataverse's metadata requests from source files, a live environment or both, on a server or in a
browser.

<!-- K362 -->
### Metadata API

The metadata API package answers requests in the shapes of Dataverse's Web API from the effective metadata. It maps a
request to a response; a local process, a web service or a web worker in a browser supplies the transport.

## Example

## How it works

<!-- K321 -->
| Property | Meaning |
|---|---|
| Complete for the metadata API | Values that Dataverse derives are filled in, such as a lookup's targets from its relationships |

<!-- K363 -->
| Area | Content |
|---|---|
| Metadata | `EntityDefinitions` with attributes, alternate keys and relationships, `RelationshipDefinitions`, `GlobalOptionSetDefinitions`, with Dataverse's property names, derived metadata classes such as the subclasses of `AttributeMetadata`, and query options |
| Component instance records | The records of the entities whose records are component instances, such as `systemform`, `savedquery`, `appmodule`, `sitemap`, `webresource`, with the attributes that calling programs read. The data API serves them, projected from the effective metadata |
| Metadata versions | A metadata version stamp on every answer, and "what changed since" |

## Rules

## How Dataverse does it

## Acceptance

<!-- K638 -->
4. a local process answers the metadata API and the data API from the workspace and a front end renders the
   app module from them, with no front end parsing solution files itself

<!-- K639 -->
5. a changed attribute label in a source file shows through the metadata API within the budget, without a restart

<!-- K652 -->
- a program written against Dataverse's metadata refresh (`RetrieveMetadataChanges`) works against the kernel unchanged

## Related
