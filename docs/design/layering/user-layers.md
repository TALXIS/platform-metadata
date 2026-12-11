# User layers

Changes that a person or a team makes to forms and views for themselves, kept above the solution layers and stored as
data.

<!-- K123 -->
### 8. User layers

Dataverse has a system layer, managed layers and one unmanaged layer, and every user sees the same effective metadata.
The kernel allows user layers above them, each owned by a user or a team. Deployed metadata is the same for everyone,
enforced, and changed only through a deployment.

<!-- K305 -->
### User layers

In Dataverse, the stack of solution layers ends at the unmanaged layer, and everyone sees the same result. The kernel
allows user layers above the unmanaged layer, owned by a team or by one user. Nothing beneath changes: a stack resolved
without user layers gives exactly Dataverse's result.

## Example

## How it works

## Rules

<!-- K125 -->
- DO hold the user layer of a team or a user as differences against what lies beneath, so that the user layer
  survives a deployment and removing it restores what lies beneath

<!-- K126 -->
- DO let deployed metadata decide what a user layer may change, as managed properties do

<!-- K127 -->
- DO NOT make the data model, security or behavior personal. Presentation can be

<!-- K128 -->
- DO NOT assume in a consumer that the effective metadata is the same for everyone, hard-code the list of scopes in
  the resolution of user layers, or write a personal change into a solution

<!-- K307 -->
- DO apply a user layer again after a deployment changes the component instance beneath it. A difference in the
  user layer whose component element is no longer present beneath it is dropped and reported to the user or team that
  owns the user layer

<!-- K308 -->
- DO let deployed metadata decide what a user layer may change, as managed properties do for solution layers. A
  property of a component instance or a component element is enforced, open to a team, or open to each user

<!-- K309 -->
- DO ignore and report a difference that touches an enforced property or component element

<!-- K310 -->
- DO put presentation only in a user layer: the layout of a form, the attributes, order and filter of a view,
  navigation, the arrangement of commands, formatting. The data model, security and behavior are deployed metadata

<!-- K311 -->
- DO let a person keep several variants of a component instance, choose the active one, and reset by removing the
  user layer

<!-- K312 -->
- DO NOT put a user layer into a solution. It is data, stored by a data service with the user or team it belongs to

<!-- K313 -->
- DO resolve user layers in the kernel, which receives them as contributions with the user or team that owns them.
  The kernel's resolution also runs in a browser, so a front end can apply a user layer where the runtime knows
  nothing about user layers

## How Dataverse does it

## Acceptance

<!-- K129 -->
Test: resolution with no user layers gives exactly what Dataverse gives. A new scope adds no code to resolution.

<!-- K661 -->
- a person's change to a form, a view, navigation or commands is seen by that person only

<!-- K662 -->
- a property or a component element that deployed metadata enforces cannot be changed by a user layer, and the
  attempt is reported

<!-- K663 -->
- a deployment that changes the component instance beneath keeps the personal change where it still applies

<!-- K664 -->
- removing the user layer restores what lies beneath, and resolving without user layers gives Dataverse's result

## Related
