---
aliases: [State, States]
---
An [[Entity]] can have several **states**, like a [[Door]] that is open or closed. It is always in exactly one of them. Added with a [[Component]].

- A state has a name and defines which parts of the nodes are blocked ([[Entity Shape]]), how far the model is turned and moved, and on which altitude of the [[Node]] it stands (lowest, center or highest point).
- The entity is always on all [[Node|nodes]] that any of its states needs, so nothing else can be placed there.
- **Changing the state** plays an animation, or happens immediately. The old state counts until the animation is done, then the [[Navmesh]] and [[Vision]] are updated. It can't be changed again meanwhile.
- Each [[Actor]] remembers in which state they have last seen an entity.

States don't decide when they change. If characters should be able to do it, the entity is also an [[Interactable]].

Code: `Comp_States.cs`, `CompProperties_States.cs`, `EntityState.cs`, `Entity.States`
