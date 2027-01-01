An ability is something a character in [[Capture The Flag]] can do by button, like opening a [[Door]], climbing a [[Ladder]] or going to jail.

- **Shown**: there is a button whenever there is something to use it on, for example when standing next to a door.
- **Available**: only if the character is able to do it. If not, the button is grey and its tooltip says why.
- Some abilities need a certain level of the interaction [[Skills|skill]].
- Using it costs action points and energy, some are free. The cost is paid first, then the effect happens.
- **Cooldown**: some can only be used again after a few turns. A small tab on the button shows how many are left. It also counts down in jail.
- **Scavenge** (only the Scavenger): find a random [[Item]] for the empty carry slot, never equipment. Rare ones are as rare as on the map. Costs 6, only in enemy territory, with a cooldown of 5 turns.
- **Rest** costs a full turn of action points but no energy. It gives the energy regeneration of a turn one more time.
- Hovering a button highlights what it is used on in the world.
- **Icons**: the black icon says what is done. The small picture next to it says with what: held items have a frame like in the item slots, things in the world (an item on the ground, a [[Mysberry Bush]]) have none.
- The buttons are sorted into groups: items, things in the world, special ones (Scavenge), general ones.
- **Shared buttons**: if the same ability with the same icon can be used on several things, there is one button for all of them, like for dropping one of two items. Clicking it opens a menu to choose. Options that are not possible are grey and say why.
- An [[Interactable]] next to the character has a button with its own name and icon, like "Open Door". It is only needed to close things, or to open one without walking through. When walking, characters open doors on their way for the same cost.
- For some, something in the world has to be chosen first: a [[Node]] (like for placing an [[Item]]), an [[Entity]] or a [[Wall Column]]. Everything possible is yellow and the hovered one is marked or pulses. Only what the player sees right now can be chosen. Left click confirms, right click or Esc cancels.
- Characters that are in jail or trapped can't do anything. After jail, they can only respawn.

Code: `Defs/AbilityDefs.cs` (all abilities), `Character/Ability` (what they do), `AbilityTargeting.cs` (choosing something in the world)
