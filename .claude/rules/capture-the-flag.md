---
paths:
  - "Assets/Scripts/CaptureTheFlag/**"
---

# Capture The Flag reference

- `CtfGame : GameLoop`: menu, lobby, starting matches. `CtfMatch`: all logic of one match, driven by `MatchState`. `CtfMapGenerator`: places flags, zones, characters and items on the generated world.
- `Player` is a match participant wrapping a framework `Actor`; `AIPlayer : Player` is the NPC. Characters are `CtfCharacter : MovingEntity`, with attributes coming from skills with 0-3 stars (`SkillDefs`, what each star does is in `SkillValues`).
- Turns: each character has action points and stamina; an action costs both. Singleplayer has a player turn, then an NPC turn. Multiplayer turns are simultaneous.
- **Character actions** (`Character/Action`): subclass `CharacterAction` (or `SpecialCharacterAction` for button actions), implement `OnStartPerform`, `DoPause`, `DoUnpause`, `GetNetworkAction`, and call `EndAction()` when done. Offer it from `CtfCharacter` (`GetPossibleMoves` / `GetSpecialActions`) and handle its message type in `CtfMatch.OnNetworkMessageReceived`.
- **AI**: each character has a role and one `AICharacterJob`. `GetJobForNextAction()` decides whether to keep or switch the job, `GetNextAction()` returns the action or null. `AIPlayer` runs characters one after another in random order, but any character that can tag an opponent directly always acts first (`GetDirectTagAction()`). New job: class in `AI/Jobs` plus a value in `AICharacterJobId`.
- **Network**: TCP with JSON messages, host runs `NetworkServer`. Only actions are synced, not state, so the simulation must be deterministic: same seed, and no unsynced randomness affecting game state. Messages arrive **on another thread**: only set flags or queue there and handle them in the tick.
- **Items**: `CtfItem : Entity`, held in the framework's entity inventory (max. one). In progress for v0.0.7, planned items are in `Assets/Documentation/Projects/Capture The Flag/CTF Backlog.md`.
- The class is `CtfCharacter`, but its files are named `CTFCharacter.cs`, `Comp_CTFCharacter.cs` and `CompProperties_CTFCharacter.cs`.
