# Diagnostics

How a problem is reported: its diagnostic code, severity and location, and the workspace edit that fixes it.

<!-- K253 -->
### Diagnostics and validation rules

A diagnostic has a diagnostic code, a severity, the component instance it is about, optionally a path inside the
component instance, and a position with a range in the source file it came from. Readers and validation rules report
the same C# type; there is no second C# type for results.

## Example

## How it works

<!-- K727 -->
Problems are reported with the core `Diagnostic`: a stable code, a severity (Error or Warning), a message and an
optional `SourceLocation`. At design time the location points into a solution file; at run time, for a query stored in
a record, it points into the query text and the file path is empty. Workspace validation reports them as
`ValidationResult`s with the diagnostic's code.

## Rules

<!-- K006 -->
- Checkable: every problem is a diagnostic with a file, a line and a column

<!-- K152 -->
- DO report a problem as a diagnostic with a stable code, its component instance and a position

<!-- K254 -->
- DO give every validation rule a descriptor with its diagnostic code, title and default severity

<!-- K256 -->
- DO name the workspace edit that fixes a diagnostic, where one exists

<!-- K431 -->
- DO give every validation rule of the kernel one descriptor for its diagnostics: its code, title and default severity

<!-- K436 -->
- DO set severity per code, by build settings and by validator options. The kernel's severities are error and warning
  only

<!-- K728 -->
- **Callers decide from the code, never the message.**

## How Dataverse does it

## Acceptance

<!-- K624 -->
- a broken reference is reported where it is written, with a range

<!-- K637 -->
3. validation reports every reference that does not resolve, with a diagnostic code, the component instance and a
   position, in a machine-readable form

## Related
