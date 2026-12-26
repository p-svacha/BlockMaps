Todo's for [[Capture The Flag]].

## v0.0.7: Items
- [ ] add item actions
	- drop always available (except when on other item)
	- swap item available when on other item
	- item-specific actions (i.e. "consume")
- [ ] hovering item shows more info
- [ ] show item actions on float menu when clicking item
- [ ] Add Items to CTF:
	- new Comp_CtfItem & CompProperties_CtfItem
	- Active or Passive
	- Characters can hold 1 item at a time
	- Item is shown in CharacterInfo next to bars in a little square
	- new action: use item
	- new action: drop item
	- new actions are added to special actions
	- new actions can also be done by clicking on item in character info
- [ ] Walking on an item adds it to the characters inventory if they don't hold another item yet
- [ ] REQUIRES HEDIFF SYSTEM that some items can give
	- Hediff: "Motivated"
	- Hediff: "Visible"

### List of items
- **Active**: Items that can be activated any time
	- **Consumables**: Foods/Drinks for instant stamina & AP regeneration, maybe other lasting effect, free to use
		- Apple: +20 stamina
		- Carrot: +10 stamina, "Carrot" for 5 turns (Vision +3)
		- Cheese: +40 stamina
		- Energy-Drink: +10 AP, +10 stamina
		- Dog treat: usable by dogs only, +20 stamina, "Motivated" for 5 turns (Running +3, Regeneration +3)
	- **Utility**: Items with a unique effect, cost AP to use
		- Recall-Whistle: Usable only by humans. Choose a friendly dog to instanly teleport nearby.
		- Tag-Gun: Tag any opponent in your territory with direct line of sight
		- Camouflage cloak: Get "Invisible" for 2 turns
- **Passive**:
	- **Equipment**: Items that are worn by the character and visible.
		- Spyglass: Vision +5
		- Running shoes: Running +5
		- Water helmet: Regeneration +5
- **Placeable**: Items that are placaeble in the world
	- **Traps**: 2x2 items, invisible to the opponent, trigger an effect when they step on it
		- Jail trap: Victim gets sent to jail immediately
		- Bear trap: Immobilizes victim for 3 turns and makes them visible
		- Catapult trap: Victim gets catapulted towards their direction ~40 tiles.
		- Color trap: Victim gets "Visible" for 5 turns
	- **Utility**: items, lasting for x turns
		- Camera: Gives a medium amount vision around it for 5 turns
		- Scanner: Flying, Gives a huge amount of vision around it for 1 turn
- **Companion**: Neutral characters that can be activated to become part of your Temperature
	- **Robots**: Characters with battery life (BL) instead of stamina, depletes (-5) instead of regenerates each turn. Disappear when battery is empty
		- Little Robot: Low stat character with 100 BL

## v0.0.7: Other
- [ ] Alberto should be able to climb cliffs and more walls
- [ ] "Scenting" Skill to detect things and flag outside of vision range:
	- 0 for humans, high for dogs
	- Scented things get drawn as kind of a blob near the item (not revealing where and what EXACTLY it is)
- [ ] Notifications:
	- Rimworld like messages that appear for a player on certain triggers
	- Messages can have related entities, that the camera jumps to when clicked on (cycles through them with each click)
	- also shows arrows towards related entities when hovering over it
	- Examples for notifications
		- enemy gets visible
		- character has been tagged (with reason)
		- enemy stood on your trap
		- you stood on enemy trap

## v0.0.8
- [ ] try hosting a dedicated server that handles connections
- [ ] if that works, create lobby browser
- [ ] if that works, try hosting the game on a website

## From playtest
- [ ] dropping an item makes color weird on nodes you can go on
- [ ] moving characters should have indicator on top rowd
- [ ] enemies disappear for a second when moving through own character
- [ ] items should have tooltip what they do
- [ ] make flag pole be in center of tile
- [ ] game crashes on winning
- [ ] give preview of where climbing is possible without needing ability to move there right now
- [ ] AI flees from ally towards its own territory, even though own character is closer to the center than it. It should go further into enemy territory
- [ ] mark nodes in neutral territory with enemies on them not as passable/green

## Unsorted
- [ ] give everyone names
- [ ] turn counter and display
- [ ] Improve performance for far away pathfinding or disable, just find a solution for the lag spikes
- [ ] Lobby: Back to Menu Button
	- with proper server stop as host
	- and server disconnect as client
	- send message to others in lobby that player left
- [ ] more general modifier system
	- modifiers have a duration and effect, name, description, icon
	- move jail time to modifier
	- add ui for modifiers
- [ ] Rework hover pathfinding
	- Hover on unreachable node = no path preview
	- Hover on node with !canStandOn = red path preview
	- Hover on node within possible moves = green path preview
	- Hover on reachable node outside possible moves = yellow path preview
	- Cache paths (forever since they can never change atm)
	- Path preview max distance: If distance is bigger take node in that direction that is at max distance and show path to there
	- Clicking on yellow path moves as far as possible
