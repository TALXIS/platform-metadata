# Workload contract

What a workload offers to people and agents, described once, so that every front end, API and conversation presents the
same workload.

<!-- K116 -->
### 7. Workload contract

A workload is the same workload on a graphical front end, in a conversation, through an API and for an agent.

<!-- K206 -->
### Workloads

A workload is what a person works in: entities, the forms and views over them, navigation, commands and business
rules, presented through app modules and code apps. It is the same workload on a graphical front end, in a
conversation, through an API and for an agent.

## Example

## How it works

<!-- K207 -->
The kernel describes a workload as its workload contract, computed from the effective metadata for whoever is asking
and in which app module:

- the entities it includes and what may be done with each
- for an entity, the attributes a form exposes, with their attribute types, requirement levels, default values and
  validation
- its views, as named queries with their attributes
- its commands, each with its parameters and the rule that says when it is available
- the business rules that govern all of these

<!-- K208 -->
| Channel | Presentation of the workload contract |
|---|---|
| Graphical front end | Adds the layout |
| Conversation or agent | Entities as resources, views as queries, commands as tools with JSON schemas derived from the metadata |
| API caller | The same metadata through the metadata API and the data API |

<!-- K209 -->
Presentation is metadata as well. What Dataverse declares, such as forms, views and sitemaps, belongs to built-in
component types. What a front end adds, such as a task plan, a map or the setup of a list, is a
configured component type whose component type definition the front end publishes. The kernel checks a
component instance of that configured component type against its component type definition and against the entities
and attributes it names. A layout is advice to a channel and never carries a business rule.

<!-- K371 -->
### Workload contract

An API package produces the workload contract of one workload for one resolution context, for any channel to present
([workloads](#workloads)).

<!-- K372 -->
| Consumer | Receives |
|---|---|
| Graphical front end | The workload contract with layout, served through the metadata API and the data API |
| Conversation or agent | Entities as resources, views as queries, forms as the attributes a create or an update takes, and commands as tools, each with a JSON schema derived from the metadata. An agent works in an app module as a person does, without a browser |
| Any other calling program | The same metadata through the metadata API and the data API, so a front end written from scratch gets the same workload |

## Rules

<!-- K118 -->
- DO describe once what a workload lets a caller do: its entities and attributes, queries, commands, and the
  business rules that govern them

<!-- K120 -->
- DO NOT make a front end the only place a business rule holds. A front end may evaluate a business rule early to
  respond faster

<!-- K121 -->
- DO NOT allow a business rule on a form that an API call can bypass, a command that exists only as a script in one
  front end, or behavior without a declaration

<!-- K210 -->
No channel carries logic of its own. The kernel produces the workload contract; reading and writing data, running
commands and enforcing business rules belong to the backend, which enforces the same business rules for every channel.
Logic that exists only in one front end, such as a script on a form or on a button, is outside the workload contract.
The kernel reports such logic, so that the behavior other channels lack is known.

## How Dataverse does it

## Acceptance

<!-- K122 -->
Test: a caller that uses only an API gets the same refusals and computed values as the graphical front end. An agent
uses a workload through its workload contract, without a browser.

<!-- K640 -->
6. an acceptance test clicks through the app module, and the same test passes against Dataverse; a step that names an
   attribute that does not exist is reported before the test runs

<!-- K656 -->
- a business rule declared once refuses the same input from the graphical front end, from a call to the data API and
  from an agent

<!-- K657 -->
- an agent uses a workload through its workload contract, without a browser, and can do there what a person can

<!-- K658 -->
- a front end written against the metadata API and the data API alone gets the same workload

<!-- K659 -->
- for an existing workload, the kernel lists the logic that other channels will not have

## Related
