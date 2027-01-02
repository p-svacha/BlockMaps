Every item has its own page, with its rarity and type as properties. This table lists all of them by itself and can be filtered.

```base
filters:
  and:
    - file.inFolder("Projects/Capture The Flag/Items")
    - file.ext == "md"
views:
  - type: table
    name: All items
    order:
      - file.name
      - Rarity
      - Type
    sort:
      - property: Rarity
        direction: ASC
  - type: table
    name: Common
    filters:
      and:
        - Rarity == "Common"
    order:
      - file.name
      - Rarity
      - Type
  - type: table
    name: Rare
    filters:
      and:
        - Rarity == "Rare"
    order:
      - file.name
      - Rarity
      - Type
  - type: table
    name: Epic
    filters:
      and:
        - Rarity == "Epic"
    order:
      - file.name
      - Rarity
      - Type
  - type: table
    name: Legendary
    filters:
      and:
        - Rarity == "Legendary"
    order:
      - file.name
      - Rarity
      - Type
  - type: table
    name: Unique
    filters:
      and:
        - Rarity == "Unique"
    order:
      - file.name
      - Rarity
      - Type
  - type: table
    name: Consumable
    filters:
      and:
        - Type == "Consumable"
    order:
      - file.name
      - Rarity
      - Type
  - type: table
    name: Equipment
    filters:
      and:
        - Type == "Equipment"
    order:
      - file.name
      - Rarity
      - Type
  - type: table
    name: Placeable
    filters:
      and:
        - Type == "Placeable"
    order:
      - file.name
      - Rarity
      - Type
  - type: table
    name: Single-Use
    filters:
      and:
        - Type == "Single-Use"
    order:
      - file.name
      - Rarity
      - Type
  - type: table
    name: Passive
    filters:
      and:
        - Type == "Passive"
    order:
      - file.name
      - Rarity
      - Type

```

## Slots
Characters in [[Capture The Flag]] have two slots, with one item in each. Picking up, swapping, dropping, throwing and using items are [[Ability|abilities]]. They are free, except for throwing and using some items.

- **Carry**: everything except equipment, also the flag. Needs level 1 of the interaction [[Skills|skill]].
- **Equipment**: items that are worn (Running Shoes, Trekking Poles, X-Ray Glasses). Needs level 2, so dogs can't have any. Can't be thrown. Everyone who sees the character also sees what they wear (see [[Attachment]]).

Picking up or swapping an item only affects the slot it belongs to.

Items fly up and onto the character who picks them up, also from a [[Mysberry Bush]] or when scavenging. The character already holds them during that, but has to wait until they land. Dropped items fly to their tile. Flights can only be seen by those who see both ends.

**Throwing**: the carried item (also the enemy flag) lands on any visible tile in range that has no item yet. It costs more the farther and higher the tile is, and less the lower it is. With more stars in the interaction [[Skills|skill]], the same throw is cheaper, so the range is bigger.

## Type
The type decides in which slot an item goes, how it is used and which level of the interaction [[Skills|skill]] is needed.

- **Passive** (1): gives a [[Modifier]] while being held (the [[Flag]]).
- **Equipment** (2): same, but goes in the equipment slot (Running Shoes, Trekking Poles, X-Ray Glasses).
- **Consumable** (1): consumed once, by the holder or directly from the ground without picking it up, for energy, action points and/or a [[Modifier]]. Never more than the maximum. It flies onto the character in the same way, and the effect comes when it lands.
- **Placeable** (2): placed in the world once (Camera, traps), see below.
- **Single-Use** (2): used once for any other effect (Camouflage Cloak, [[Sledgehammer]]). The cloak flies like a consumable.

## Placeables
Placeable items put an [[Entity]] in the world when used, up to 4 nodes away and only on visible ground. It belongs to the player who placed it and can disappear after some turns.

**Traps** can't be seen by the opponent. They can be placed on top of invisible characters and hidden traps, so nothing is given away. A trap goes off when an opponent walks onto any of its tiles: they stop there, only pay for the distance they walked, and the trap is gone. Being on a tile when the trap gets placed doesn't count.
The owner of the trap then knows where the victim is, except if they go to jail.

## Rarity
The rarity decides how often an item spawns and the color of its frame: common (40%), rare (30%), epic (20%), legendary (10%). Within a rarity, every item has the same chance. Each single item must always be more likely than each item of the next rarer one, else the game throws an error at the start. So with more rare items, some commonness may have to change too. Items also spawn on [[Water|water]]. The item frequency in the game setup decides how many there are. The Scavenger can find new ones during the match (see [[Ability]]). The [[Flag]] is unique and never spawns randomly, and a [[Mysberry]] only grows on a [[Mysberry Bush]].

A character that goes to jail drops all their items where they were, or on the closest tiles without an item.

Code: `Defs/ItemDefs.cs` (all items), `Defs/PlaceableDefs.cs`, `Defs/ItemCategoryDef.cs`, `Defs/ItemRarityDef.cs`, `Item/CtfFlag.cs`
