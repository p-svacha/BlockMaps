---
aliases: [Defs]
---
A blueprint for content, inspired by RimWorld. Everything that exists in several variants has one: `EntityDef`, `SurfaceDef`, `WallShapeDef`, `WallMaterialDef`, `StatDef`...

- Written in C#, no ScriptableObjects.
- Loaded into a `DefDatabase` when the project starts. Shared defs come from the framework, each project adds its own.
- Checked when loading. A setup that doesn't work with all systems throws an exception, so a valid def always works.
- Access in code with `EntityDefOf.Rock_01_Small`.

Code: `Base/Def` (the system), `Defs` (def types and content)
