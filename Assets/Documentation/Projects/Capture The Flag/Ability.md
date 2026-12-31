An ability is something a character in [[Capture The Flag]] can do by button, like opening a [[Door]], climbing a [[Ladder]] or going to jail.

- **Shown**: there is a button whenever there is something to use it on, for example when standing next to a door.
- **Available**: only if the character is able to do it. If not, the button is grey and its tooltip says why.
- Some abilities need a certain level of the interaction [[Skills|skill]].
- Using it costs action points and energy, some are free.
- **Scavenge** (only the Scavenger): find a random [[Item]] for the empty carry slot, never equipment. Rare ones are as rare as on the map. Costs 6, only in enemy territory. A [[Modifier]] shows when it can be used again (after 5 turns).
- **Rest** costs a full turn of action points but no energy. It gives the energy regeneration of a turn one more time.
- Hovering a button highlights what it is used on in the world.
- Every [[Interactable]] next to the character has its own button with its own name and icon, like "Open door". It is only needed to close things, or to open one without walking through. When walking, characters open doors on their way for the same cost.
- For some a [[Node]] has to be chosen first, like for placing an [[Item]]: the possible nodes are yellow and the hovered one is marked. Left click confirms, right click or Esc cancels.
- Characters that are in jail or trapped can't do anything. After jail, they can only respawn.

Code: `Defs/AbilityDefs.cs` (all abilities), `Character/Ability` (what they do), `AbilityTargeting.cs` (choosing a node)
