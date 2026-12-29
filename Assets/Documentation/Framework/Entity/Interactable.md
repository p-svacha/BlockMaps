---
aliases: [Interactables]
---
A [[Component]] for an [[Entity]] that has several **states**, like a [[Door]] or a [[Sliding Gate]] that is open or closed. A [[Moving Entity]] can switch between them.

- A state defines which parts of the nodes are blocked ([[Entity Shape]]), and how far the model is turned and moved.
- The entity is always on all [[Node|nodes]] that any of its states needs, so nothing else can be placed there.
- **Changing the state** plays an animation. The old state counts until it is done, then the [[Navmesh]] and [[Vision]] are updated. Nobody else can use it meanwhile.
- The entity defines an icon, how long that takes, what it costs and which interaction skill is needed (none, basic, intermediate or advanced).

If an interactable is the only thing in the way and another state would free it, characters with enough skill use it on their way (see [[Transition]]). So they open closed doors, but also close open ones that block their side.

Code: `Comp_Interactable.cs`, `CompProperties_Interactable.cs`, `InteractableState.cs`, `InteractionCategory.cs`, `InteractTransition.cs`, `InteractableEntityDefs.cs`
