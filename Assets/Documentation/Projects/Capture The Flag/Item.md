Every item has its own page, tagged with its rarity and type. The list below can be filtered at its top left, and the tag panel of Obsidian shows the same.

```base
filters:
  and:
    - file.hasTag("item")
views:
  - type: table
    name: All items
    order:
      - file.name
      - file.tags
      - Rarity
      - Type
  - type: table
    name: Common
    filters:
      and:
        - file.hasTag("rarity/common")
    order:
      - file.name
      - file.tags
  - type: table
    name: Rare
    filters:
      and:
        - file.hasTag("rarity/rare")
    order:
      - file.name
      - file.tags
  - type: table
    name: Epic
    filters:
      and:
        - file.hasTag("rarity/epic")
    order:
      - file.name
      - file.tags
  - type: table
    name: Legendary
    filters:
      and:
        - file.hasTag("rarity/legendary")
    order:
      - file.name
      - file.tags
  - type: table
    name: Consumable
    filters:
      and:
        - file.hasTag("type/consumable")
    order:
      - file.name
      - file.tags
  - type: table
    name: Equipment
    filters:
      and:
        - file.hasTag("type/equipment")
    order:
      - file.name
      - file.tags
  - type: table
    name: Utility
    filters:
      and:
        - file.hasTag("type/utility")
    order:
      - file.name
      - file.tags

```

## Slots
Characters in [[Capture The Flag]] have two slots, with one item in each. Picking up, swapping, dropping, throwing and using items are [[Ability|abilities]]. They are free, except for throwing and using some items.

- **Carry**: everything except equipment, also the flag. Needs level 1 of the interaction [[Skills|skill]].
- **Equipment**: items that are worn (Running Shoes, Trekking Poles, X-Ray Glasses). Needs level 2, so dogs can't have any. Can't be thrown. Everyone who sees the character also sees what they wear (see [[Attachment]]).

Picking up or swapping an item only affects the slot it belongs to.

**Throwing**: the carried item (also the enemy flag) lands on any visible tile in range that has no item yet. It costs more the farther and higher the tile is, and less the lower it is. With more stars in the interaction [[Skills|skill]], the same throw is cheaper, so the range is bigger.

## Type
The type decides in which slot an item goes, how it is used and which level of the interaction [[Skills|skill]] is needed.

- **Passive** (1): gives a [[Modifier]] while being held (the [[Flag]]).
- **Equipment** (2): same, but goes in the equipment slot (Running Shoes, Trekking Poles, X-Ray Glasses).
- **Consumable** (1): consumed once, by the holder or directly from the ground without picking it up, for energy, action points and/or a [[Modifier]]. Never more than the maximum.
- **Utility** (2): used once for any effect (Camouflage Cloak, Camera, traps).

## Placeables
Some items place an [[Entity]] in the world when used, up to 4 nodes away and only on visible ground. It belongs to the player who placed it and can disappear after some turns.

**Traps** can't be seen by the opponent. They can be placed on top of invisible characters and hidden traps, so nothing is given away. A trap goes off when an opponent walks onto any of its tiles: they stop there, only pay for the distance they walked, and the trap is gone. Being on a tile when the trap gets placed doesn't count.
The owner of the trap then knows where the victim is, except if they go to jail.

## Rarity
The rarity decides how often an item spawns and the color of its frame: common (60%), rare (25%), epic (11%), legendary (4%). Items also spawn on [[Water|water]]. The item frequency in the game setup decides how many there are. The Scavenger can find new ones during the match (see [[Ability]]). The [[Flag]] is unique and never spawns randomly.

A character that goes to jail drops all their items where they were, or on the closest tiles without an item.

Code: `Defs/ItemDefs.cs` (all items), `Defs/PlaceableDefs.cs`, `Defs/ItemCategoryDef.cs`, `Defs/ItemRarityDef.cs`, `Item/CtfFlag.cs`
