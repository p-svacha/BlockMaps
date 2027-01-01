# BlockMaps

Unity 6 project (exact version in `ProjectSettings/ProjectVersion.txt`), built-in render pipeline, legacy `Input`, uGUI + TextMeshPro. A framework for grid-based 3D worlds (navmesh, pathfinding, actor-based vision), plus projects using it. Written entirely by hand by the owner before AI assistance.

**Top priority when writing code: keep the existing style, architecture and patterns.** Find the closest existing equivalent and mirror it. Do not modernize, reformat or restructure code beyond the task. If a pattern seems to need changing, propose it instead of doing it.

## Layout

All code is in `Assets/Scripts` (one assembly, no asmdefs, no tests):

| Folder | Namespace | What |
|---|---|---|
| `BlockmapFramework/` | `BlockmapFramework` (+ `.WorldGeneration`) | The framework |
| `BlockEditor/` | `WorldEditor` | World editor, also the testbed for the framework |
| `CaptureTheFlag/` | `CaptureTheFlag` (+ `.AI`, `.UI`, `.Network`) | Turn-based 1v1 tactics game, SP + P2P multiplayer |
| `TheThoriumChallenge/` | `TheThoriumChallenge` | Early-stage creature roguelike |
| `Helper/`, `UIBase/` | mostly global | Utilities, noise library (`UltimateNoiseLibrary`), shared UI |

One scene per project in `Assets/Scenes`. Assets are loaded by path from `Assets/Resources`; saved worlds are XML in `Assets/StreamingAssets/SaveData`.

Details load automatically from `.claude/rules/` when working on matching files: `framework.md`, `block-editor.md`, `capture-the-flag.md`, `thorium-challenge.md`. Read the relevant one first when planning before opening files.

Owner's docs: `README.md` (public overview) and the Obsidian vault `Assets/Documentation`: a mini-wiki with one short page per term (`Framework/` with subfolders for bigger topics, `Guides/`, start at `Home.md`), one folder per project in `Projects/`, and `Todo/` with one backlog each for the framework and the projects. Read these only when relevant.

## Architecture rules

- **Dependency direction**: games and editor use the framework, never the reverse. (The editor also uses both games.)
- **Plain C# simulation**: `World`, nodes, entities, comps are not MonoBehaviours. MonoBehaviours are only for the `GameLoop` subclass per project, UI, editor tools, camera, chunk meshes/renderers, network.
- **GameLoop**: `Tick()` (fixed 60 TPS) holds all simulation and state. `HandleInputs()`, `OnFrame()`, `Render(alpha)` run per frame. World system updates run in `FixedUpdate` on purpose, do not move them.
- **Defs** (inspired by RimWorld): all content is defined in C# as `Def` subclasses, no ScriptableObjects. Look up with `XDefOf.Name` or `DefDatabase<T>`. `XDefs` and `XDefOf` share the file `XDefs.cs`. If `XDef` itself is small (a few attributes, no real logic), all three are in `XDef.cs`. The order is always Def, Defs, DefOf. If the defs of a type are split over several files, `XDef` has its own file and each file ends with the DefOf of its defs (own class like `RetroSurfaceDefOf`, or `partial` like `EntityDefOf`, with `[DefOf]` only on the main part).
- **Entities are composed**: `EntityDef.Components` (`CompProperties_X`) creates `Comp_X : EntityComp`. Subclass `Entity`/`MovingEntity` only for behaviour that doesn't fit a comp.
- **All world changes go through `World`** (`CanBuildX` / `BuildX` / `RemoveX`, documented in `IWorld`), with `updateWorld: true` at runtime and `false` in world generation.

## Code style

- Allman braces, 4 spaces, block-scoped namespaces, one type per file named after it (small related enums may share the file, `Def` classes are grouped, see Defs above). C# 9.
- PascalCase for types, methods, properties and fields, **including private fields** (`private HashSet<BlockmapNode> HighlightedNodes`). camelCase for locals and parameters, and for private backing fields of a property (`private int id; public override int Id => id;`). Constants mostly `UPPER_SNAKE_CASE`.
- Underscore names mark the variant of a concept: `Comp_Movement`, `CompProperties_Movement`, `Action_Movement`, `AIJob_Flee`, `Ability_Bite`, `WorldGenerator_Forest`, `UI_Lobby`.
- Explicit types over `var`. Target-typed `new()` only for fields and defaults.
- `/// <summary>` on classes and non-obvious members, with `<br/>` for further lines. Short `//` comments labelling the steps inside longer methods.
- `#region` groups in larger classes: Init, Update / Tick, Actions, Draw, Getters, Save / Load.
- One-line guard clauses without braces (`if (node == null) return;`). Expression-bodied getters. LINQ is used freely outside hot paths.
- Properties as `{ get; private set; }`, in Defs `{ get; init; } = DEFAULT`.
- Named arguments for bare literals: `updateWorld: true`, `callback: OnDone`.
- Fail loudly: `throw new System.Exception($"...")` with a specific message. No silent fallbacks.
- Write `System.Action` / `System.Exception` in files that don't import `System` (avoids the `Random` clash).
- Hooks are `protected virtual void OnX() { }`, events are `event System.Action OnX`, async flows use `System.Action callback` parameters. No coroutines or async/await.

## Working here

- Check for an existing helper first: `HelperFunctions` (directions, corners, colors, UI), `ListExtensions` (`RandomElement`, `GetShuffledList`), `DictionaryExtensions` (`GetWeightedRandomElement`), `ResourceManager`/`MaterialManager` (cached loading).
- Compile check after changing C#: `bash .claude/scripts/compile-check.sh` (~2 seconds, works while Unity is open). It proves compilation only; behaviour, visuals and scenes must be checked by the owner in Unity.
- UI references and prefabs are wired in the inspector. Small hookups can be edited directly in the `.unity` file; tell the owner to reload the scene. Don't hand-edit `.prefab` or `.meta` files; tell the owner what to hook up.
- When moving, renaming or deleting an asset or script, do the same with its `.meta`.
- C# files use CRLF. `ISaveAndLoadable.cs`, `HelperFunctions.cs` and `RidgedMultifractalNoise.cs` are not valid UTF-8: avoid rewriting them whole.
- Large files, grep before reading: `World.cs` (2600 lines), `Entity.cs` (1600), `BlockmapNode.cs` (1000), `HelperFunctions.cs` (900), `CtfMatch.cs` (830).
- If a change makes these docs wrong, update them in the same change. Keep them short.
- Same for the wiki: new concepts get a page (linked from `Home.md`), finished todos get removed (plain lists, no checkboxes). The owner reads it, so only explain how things work in a few lines, in simple words, with `[[links]]` to other terms.
