---
aliases: [Interactables]
---
A [[Component]] for an [[Entity]] with several [[Entity State|states]], like a [[Door]] or a [[Sliding Gate]]. A [[Moving Entity]] can use it to change the state.

- The entity defines an icon, what the action is called ("open"), what it costs (less with a higher interaction aptitude) and which interaction skill is needed (none, basic, intermediate or advanced).
- Nobody else can use it while the state is changing.

If an interactable is the only thing in the way and another state would free it, characters with enough skill use it on their way (see [[Transition]]). So they open closed doors, but also close open ones that block their side.

Code: `Comp_Interactable.cs`, `CompProperties_Interactable.cs`, `InteractionCategory.cs`, `InteractTransition.cs`, `InteractableEntityDefs.cs`
