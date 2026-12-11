# Validation rules

Which checks run over a workspace and its effective metadata, what each may read, and which checks hold only on
Dataverse.

## Example

## How it works

<!-- K170 -->
Validation rules are a role, not one nupkg: a validation rule lives with the component type or the nupkg it concerns.

<!-- K725 -->
Workspace validation runs both steps on every saved query (`SavedQueryValidator`, `ValidationStage.Query`), in any of the forms a
view file holds the query in: nested markup, CDATA sections or escaped text. A `<fetchxml>` holds one FetchXML document,
so text or a second XML element next to a nested `<fetch>` is TXQ001. Findings point at the line and column in the view
file, mapped through each CDATA section on its own; in escaped text a column is off by the characters the escapes before
it add. `SavedQuery.xsd` accepts any content in `<fetchxml>`: this check is the only one that reads it, so each mistake
is reported once.

<!-- K752 -->
- `CmtDataSchemaValidator` checks the schema on its own; `CmtPackageValidator` checks `data.xml` against it.

## Rules

<!-- K096 -->
- DO NOT pass an integrity check because nothing was loaded to check against

<!-- K257 -->
- DO keep validation rules about the metadata neutral to the runtime. A validation rule that holds only on Dataverse
  lives in the Dataverse runtime profile, under that profile's diagnostic codes

<!-- K258 -->
- DO give a validation rule read-only access to the effective metadata and to the component instance it checks

<!-- K259 -->
- DO make a validation rule declare what it reads, so that after a change only the validation rules whose inputs
  changed run again

<!-- K262 -->
- DO report as a warning an XML file whose root XML element no XML schema declares. A component instance of a
  component type the kernel does not know must not fail validation

<!-- K263 -->
- DO NOT check a component instance of a configured component type against an embedded XML schema. The kernel checks
  it against the metadata of its entity

## How Dataverse does it

## Acceptance

<!-- K620 -->
- a workload captured from an environment is checked by the same validation rules as one loaded from source files

## Related
