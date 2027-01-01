---
paths:
  - "Assets/Scripts/BlockEditor/**"
---

# World editor reference

- `BlockEditor : GameLoop` is the entry point. It loads the global, editor and CTF defs (`CtfDefs.AddAllDefs()`, same as the game), and lists all generators and tools.
- Each tool is an `EditorTool` MonoBehaviour in `Tools/` overriding `Id`, `Name`, `Icon` and hooks such as `UpdateTool`, `HandleLeftClick`, `HandleRightClick`, `HandleKeyboardInputs`, `OnSelect`, `OnDeselect`, `OnHoveredNodeChanged`. `LadderTool` is a good compact example.
- New tool: enum value in `EditorToolId` (append at the end), tool class, public field and dictionary entry in `BlockEditor`, icon in `Resources/BlockEditor/ToolIcons`. The tool window and field references are set up in the scene.
- Conventions: left click builds, right click removes, ctrl + mouse wheel changes height. `EditorTool.GetRemovableObject()` returns the hovered entity or wall that a right click removes, which is highlighted (override `GetHighlightedObjects()` to highlight something else, like `DestroyTool`). Previews (`ObjectModel`) are green and turn red when the matching `World.CanX` check fails.
- `InteractableTool` places all entities with `Comp_Interactable`, `SpawnObjectTool` all other standalone ones.
- `WorldModifierDef` (content in `WorldModifierDefs`) exposes single generation steps that can be applied to an existing world.
- New framework features are normally made testable here.
