# Metadata snapshots

A saved copy of loaded metadata that loads again without the parser of the format it was read from.

<!-- K375 -->
### Metadata snapshots

Parsing source files is the slowest step and is not needed to answer a query. A metadata snapshot stores
effective metadata, or the contributions of one solution, so that they load without the parser of the format they were
read from.

## Example

## How it works

## Rules

<!-- K376 -->
- DO store component instances independently and address them by content, so that unchanged component instances are
  shared between metadata versions and cached indefinitely

<!-- K377 -->
- DO include an index of component instances by component type, by entity and by app module, so that a program that
  reads the metadata snapshot fetches only what it needs

<!-- K378 -->
- DO tolerate additions to the metadata snapshot format that a reader does not know

<!-- K379 -->
- DO describe a metadata snapshot by a manifest that lists each component instance with its component type, identity,
  content hash and size

<!-- K380 -->
- DO address a metadata snapshot by metadata version, so that a program that reads it caches it as immutable

<!-- K381 -->
- DO let a program that reads a metadata snapshot fetch the manifest, then only the indexes and component instances it
  needs, and start before the whole metadata snapshot has arrived

<!-- K382 -->
- DO store component instances in a compact binary form that needs no XML parser

<!-- K383 -->
- DO NOT treat a metadata snapshot as a source of truth. It is a cache of something that can be rebuilt from
  metadata sources

## How Dataverse does it

## Acceptance

## Related
