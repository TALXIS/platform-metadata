# Labels

Text shown to people in every language: how labels are held, which language is the base language, and how translations
are read and written.

## Example

## How it works

## Rules

## How Dataverse does it

<!-- K391 -->
### Labels

- The base language label is never removed by an import, even when labels are not merged

<!-- K393 -->
- An import creates a missing base language label from the first label available
- An import drops labels in languages the target environment does not have

<!-- K394 -->
The XML elements that hold labels differ between component types in the SolutionPackager format:

| Pattern | XML elements | Used by |
|---|---|---|
| Pascal case | `<LocalizedNames>/<LocalizedName>` | entities, solutions, publishers, app modules |
| Lower case | `<labels>/<label>` | form tabs, sections and cells; options of option sets |
| Lower case | `<displaynames>/<displayname>` | attributes, display names of option sets |
| Titles | `<Titles>/<Title LCID="" Title="">` | sitemap groups |

<!-- K479 K480 -->
| Id | Behavior | Evidence |
|---|---|---|
| R06 | Each label has its own solution layers | [solution layer view] |
| R07 | An import never removes the base language label, creates a missing one from the first label available, and drops labels in languages the target environment does not have | Assumed |

<!-- K545 -->
| Cited as | Page |
|---|---|
| [solution layer view] | Solution layers, maker guide: viewing solution layers, removing the unmanaged layer |

<!-- K546 -->
[solution layer view]: https://learn.microsoft.com/power-apps/maker/data-platform/solution-layers

## Acceptance

## Related
