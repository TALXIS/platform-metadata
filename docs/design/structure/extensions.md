# Extensions

How another library adds component types, formats or validation rules without a change to the kernel.

## Example

## How it works

## Rules

<!-- K182 -->
- DO assemble the default registries and validation rules in one place, for callers that want the defaults

<!-- K260 -->
- DO add validation rules from outside through one explicit entry point, the same one the kernel's own validation
  rules use

<!-- K264 -->
- DO write an extension as a library that references core and adds validation rules, and C# classes for the configured
  component types its solutions define

<!-- K265 -->
- DO register an extension through one entry point that a C# attribute on its assembly names

<!-- K266 -->
- DO let each process host decide how it finds extensions: an MSBuild item, a command line option, a project setting

<!-- K267 -->
- DO NOT let a reused build process lock an extension's assembly or load it twice

## How Dataverse does it

## Acceptance

<!-- K666 -->
Exit criterion: each is added without a change to core.

## Related
