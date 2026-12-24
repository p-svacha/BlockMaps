---
paths:
  - "Assets/Scripts/TheThoriumChallenge/**"
---

# The Thorium Challenge reference

Early prototype: turn-based creature roguelike with stages, species, classes and abilities.

- `Game : GameLoop` (singleton `Game.Instance`): loads defs, generates a stage, holds `CurrentStage` and `PlayerCreatures`.
- `Stage`: one level. Runs the turn loop with a priority queue ordered by `Creature.NextActionTime`; an action's cost in seconds delays the creature's next turn. Also handles inputs and target selection.
- `Creature : MovingEntity`: must be set up with `InitializeCreature(level, isPlayerControlled)` after spawning. HP changes are animated over ticks, with a callback when done.
- `TurnAction` (`GetCost`, `OnPerformAction`, then `EndAction()`): `TurnAction_DoNothing`, `TurnAction_UseAbility`.
- **New ability**: `Ability_X : Ability` in `Ability/Abilities` (`GetPossibleTargets`, `GetImpactedNodes`, `GetCost`, `OnPerform`, call `Finish()` when done), plus entries in `AbilityDefs` and `AbilityDefOf`, then add it to species via `CompProperties_Creature.InternalizedAbilities`. Moving is an ability too.
- **New species**: `EntityDef` in `SpeciesDefs` + `SpeciesDefOf`. Model and preview are loaded by DefName from `Resources/TheThoriumChallenge/CreatureModels/{DefName}_fbx` and `CreaturePreviewImages/{DefName}`.
- Stage generators derive from `TtcStageGenerator` (one per `Biome`) and are listed in `Game.StageGenerators`.
- `Defs/CrewDefs.cs`, `Defs/RobotDefs.cs` and `WorldGenerator_Exodus` belong to an "Exodus" outpost concept and are not loaded by `Game`.
