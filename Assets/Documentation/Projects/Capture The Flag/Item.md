Characters in [[Capture The Flag]] have two slots, with one item in each. Picking up, swapping, dropping, throwing and using items are [[Ability|abilities]]. They are free, except for throwing and using some items.

- **Carry**: everything except equipment, also the flag. Needs level 1 of the interaction [[Skills|skill]].
- **Equipment**: items that are worn (Running Shoes, Trekking Poles, X-Ray Glasses). Needs level 2, so dogs can't have any. Can't be thrown. Everyone who sees the character also sees what they wear (see [[Attachment]]).

Picking up or swapping an item only affects the slot it belongs to.

**Throwing**: the carried item (also the enemy flag) lands on any visible tile in range that has no item yet. It costs more the farther and higher the tile is, and less the lower it is. With more stars in the interaction [[Skills|skill]], the same throw is cheaper, so the range is bigger.

The category decides in which slot an item goes, how it is used and which level of the interaction [[Skills|skill]] is needed.

- **Passive** (1): gives a [[Modifier]] while being held (the flag).
- **Equipment** (2): same, but goes in the equipment slot (Running Shoes, Trekking Poles, X-Ray Glasses).
- **Consumable** (1): consumed once, by the holder or directly from the ground without picking it up, for energy, action points and/or a [[Modifier]] (apple, carrot, banana, energy drink, dog treat). Never more than the maximum.
- **Utility** (2): used once for any effect (camouflage cloak, traps).

Some items place an [[Entity]] in the world when used, up to 4 nodes away and only on visible ground.

**Traps** are placed like this and can't be seen by the opponent. They can be placed on top of invisible characters and hidden traps, so nothing is given away. A trap goes off when an opponent walks onto any of its tiles: they stop there, only pay for the distance they walked, and the trap is gone. Being on a tile when the trap gets placed doesn't count.
The owner of the trap then knows where the victim is, except if they go to jail.
- **Color trap**: "visible" for 5 turns.
- **Slime trap**: "slimed" for 5 turns: one star less in every skill. Someone with 2 stars in interaction can't open doors anymore until it ends.
- **Bear trap**: "trapped" for this turn and the next 3: can't do anything and is visible.
- **Jail trap**: the victim goes to jail, wherever the trap is.

**Dog Treat**: only dogs can eat it, others can carry it and throw it to them. Gives "Zoomies" for this turn and the next: one more star in speed and 15 action points instead of 10.

**X-Ray Glasses**: the wearer sees everything in vision range, also through walls, and invisible characters and traps too (see [[Vision]]). Known traps stay on the map after taking the glasses off. Paths still lead through them. The other player notices it by the eye above the wearer and the [[Notification]].

The rarity decides how often an item spawns and the color of its frame: common (60%), rare (25%), epic (11%), legendary (4%). Items also spawn on [[Water|water]]. The item frequency in the game setup decides how many there are. The Scavenger can find new ones during the match (see [[Ability]]). The flag is unique and never spawns randomly.

**Flag**: a passive item that belongs to a player, who always sees it while it lies on the map. It is either placed or dropped (see [[Entity State]]). It can be dropped for a teammate. The own team can only place it (see [[Capture The Flag]]), not drop, throw or swap it. A tagged carrier loses it to the tagger, who leaves the item they carried behind, but keeps their equipment. Taggers that can't carry items leave the flag where it is.

A character that goes to jail drops all their items where they were, or on the closest tiles without an item.

Code: `Defs/ItemDefs.cs` (all items), `Defs/ItemCategoryDef.cs`, `Defs/ItemRarityDef.cs`, `Item/CtfFlag.cs`
