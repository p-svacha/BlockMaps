---
paths:
  - "Assets/Scripts/CaptureTheFlag/**"
---

# Capture The Flag reference

- `CtfGame : GameLoop`: menu, lobby, starting matches. `CtfMatch`: all logic of one match, driven by `MatchState`. `CtfMapGenerator`: places flags, zones, characters and items on the generated world.
- `Player` is a match participant wrapping a framework `Actor`; `AIPlayer : Player` is the NPC. Characters are `CtfCharacter : MovingEntity`, with attributes coming from skills with 0-3 stars (`SkillDefs`, what each star does is in `SkillValues`).
- Turns: each character has action points and stamina; an action costs both. Singleplayer has a player turn, then an NPC turn. Multiplayer turns are simultaneous.
- **Character actions** (`Character/Action`): `Action_Movement` or `Action_UseAbility` (one use of an ability), sharing `GetUnavailableReason()` (null = can be performed), pausing and costs.
- **Abilities** (`Character/Ability`): everything a character does by button. New ability: `AbilityDef` in `AbilityDefs` (cost, icon, `RequiredInteraction`), field in `AbilityDefOf` if needed, and an `Ability_X : Ability` class. `GetTargets()` decides if it is shown (once per target entity), `GetUnavailableReason()` if it is available, `Perform()` must call the callback. The class is stateless, there is one instance for all characters. Characters in jail have no abilities.
- **AI**: each character has a role and one `AICharacterJob`. `GetJobForNextAction()` decides whether to keep or switch the job, `GetNextAction()` returns the action or null. `AIPlayer` runs characters one after another in random order, but any character that can tag an opponent directly always acts first (`GetDirectTagAction()`). New job: class in `AI/Jobs` plus a value in `AICharacterJobId`.
- **Network**: TCP with JSON messages, host runs `NetworkServer`. Only actions are synced, not state, so the simulation must be deterministic: same seed, and no unsynced randomness affecting game state. Messages arrive **on another thread**: only set flags or queue there and handle them in the tick.
- **Items**: `CtfItem : Entity`, held in the framework's entity inventory (max. one). The `ItemCategoryDef` (passive, consumable, simple, complex) is set in `CompProperties_CtfItem`, together with the restored stamina and the modifier the item gives (while held for passives, for `ModifierTurns` for consumables). Only items with other effects need their own `CtfItem` class. All item defs can spawn on maps, the `ItemRarityDef` decides how often (first a rarity is chosen, then an item of it) and the frame color in world and UI. Picking up, swapping, dropping and consuming are abilities, nothing is picked up automatically. Characters sent to jail drop their item. Planned items are in `Assets/Documentation/Projects/Capture The Flag/CTF Backlog.md`.
- **Modifiers**: effects on characters (`ModifierDefs`), changing skill stars or preventing to act, added with `CtfCharacter.AddModifier(def, turns)` (`Modifier.NO_LIMIT` = until removed). They count down at the start of the own turn. Jail is a modifier. Always read skills with `GetSkillLevel()`, which includes them.
- **UI colors**: `UiColors` (only for this project). Blue = important, title or interactable, white = standard text, grey = not interactable. Use `UiColors.Highlight(text)` instead of bold.
- The class is `CtfCharacter`, but its files are named `CTFCharacter.cs`, `Comp_CTFCharacter.cs` and `CompProperties_CTFCharacter.cs`.
