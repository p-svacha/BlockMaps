---
aliases: [Comp]
---
A building block that adds behaviour to an [[Entity]], for example movement or an [[Inventory]].

- `CompProperties_X` in the `EntityDef`: the settings.
- `Comp_X`: the logic, one instance per entity.

A component can react to what happens to its entity by overriding a function of `EntityComp`. All of them are empty by default:
- `OnEntityInitialized()`: the entity is completely set up.
- `Tick()`: every tick.
- `OnEntityEntered()`: a [[Moving Entity]] walked onto one of its nodes. Used by traps.

Code: `EntityComp.cs`, `CompProperties.cs`
