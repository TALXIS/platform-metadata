# Formats

How a format package reads a file set into the contributions of one solution and writes it back, and what each
format holds.

<!-- K224 -->
### Formats

A format package reads a file set into the contributions of one solution and writes them back.

## Example

## How it works

<!-- K088 -->
Byte-for-byte fidelity constrains the SolutionPackager format package. It is neither the goal of the repository nor
the acceptance test for a feature of the kernel.

<!-- K234 -->
The formats, in the order they matter:

| Format | Description |
|---|---|
| SolutionPackager folder | The layout Dataverse's own tools unpack to. Every solution kept in source control is in it, so reading and writing it without noise is a hard constraint |
| Solution zip | The packed form that is imported and exported, and that a solution nupkg carries |
| Others | The source-control format of Dataverse's Git integration, a metadata snapshot format for fast start, and formats defined by TALXIS. A new format is a new format package and changes nothing else |

## Rules

<!-- K041 -->
### Roundtrip safety is non-negotiable
The SolutionPackager format package must pass: `Load(file) → Save(file) = zero byte diff`. It must preserve unknown
XML elements and XML attributes, not drop them.

<!-- K073 -->
- DO make every format package able to write a component instance from the metadata alone, without the document it
  was read from

<!-- K074 -->
- DO NOT expose the original document outside the format package. It may be kept there to preserve the bytes of
  unchanged content

<!-- K078 -->
- DO load any solution that Dataverse's own tools produced

<!-- K099 -->
- DO write readers and writers against a file set abstraction with an in-memory implementation, so that the same code
  serves a command line, a test, an editor and a browser

<!-- K225 -->
- DO write a component instance from the metadata alone

<!-- K226 -->
- DO keep byte preservation private to the format package. It may keep the original document of a component instance and
  patch it, so that unchanged content keeps its bytes, line endings and encoding

<!-- K227 -->
- DO report what the format package could not understand as diagnostics, and preserve it

<!-- K228 -->
- DO NOT drop an unknown XML element or a component instance of a component type the format package does not know, or
  fail a load because of one

<!-- K231 -->
- DO give a format package one generic reader and writer driven by the component type definition. Most component types
  differ only in the name of their XML element, their folder and their file name pattern

<!-- K232 -->
- DO add an override only for a component type whose file layout differs in kind: an entity with its forms and views as
  files, an app module with its navigation, a binary beside a data file

<!-- K233 -->
- AVOID a reader or writer class for each component type

## How Dataverse does it

<!-- K185 -->
Component instances of configured component types are laid out in source files as their
`solutioncomponentconfiguration` record says:

- one file per component instance, `<entity set>/<key>/<logical name>.xml`, or one file for all component instances of
  an entity, `Assets/<entity set>.xml`
- subcomponents in the same shape inside the folder of their parent component instance
- component instances optionally as JSON or YAML
- a one-to-one subcomponent optionally in the folder of its parent component instance, without a `<key>` folder
- the value of a memo or file attribute optionally as a separate file beside the file of its component instance
- associations between component instances as relationship XML elements in `Customizations.xml`

<!-- K392 -->
- With its localize option SolutionPackager also writes the labels of every language to RESX files, while the XML files
  keep them inline

## Acceptance

<!-- K076 -->
Test: read a solution, discard the original documents, write, read again. The two workspaces are equal.

<!-- K606 -->
- reading, discarding the original documents, writing and reading again gives equal metadata, for every built-in
  component type

## Related
