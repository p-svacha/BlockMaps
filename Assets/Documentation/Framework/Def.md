---
aliases: [Defs]
---
A blueprint for content, inspired by RimWorld. Everything that exists in several variants has one: `EntityDef`, `SurfaceDef`, `WallShapeDef`, `WallMaterialDef`, `FenceDef`, `StatDef`...

- Written in C#, no ScriptableObjects.
- Loaded into a `DefDatabase` when the project starts. Shared defs come from the framework, each project adds its own.
- Access in code with `EntityDefOf.Rock_01_Small`.

Code: `Base/Def` (the system), `Defs` (def types and content)
