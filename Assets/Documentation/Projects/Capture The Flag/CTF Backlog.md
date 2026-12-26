Todo's for [[Capture The Flag]].

## v0.0.7: Items
- add item actions
	- drop always available (except when on other item)
	- swap item available when on other item
	- item-specific actions (i.e. "consume")
- hovering item shows more info
- show item actions on float menu when clicking item
- Add Items to CTF:
	- new Comp_CtfItem & CompProperties_CtfItem
	- Active or Passive
	- Characters can hold 1 item at a time
	- Item is shown in CharacterInfo next to bars in a little square
	- new action: use item
	- new action: drop item
	- new actions are added to special actions
	- new actions can also be done by clicking on item in character info
- Walking on an item adds it to the characters inventory if they don't hold another item yet
- REQUIRES HEDIFF SYSTEM that some items can give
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
- Alberto should be able to climb cliffs and more walls
- "Scenting" Skill to detect things and flag outside of vision range:
	- 0 for humans, high for dogs
	- Scented things get drawn as kind of a blob near the item (not revealing where and what EXACTLY it is)
- Notifications:
	- Rimworld like messages that appear for a player on certain triggers
	- Messages can have related entities, that the camera jumps to when clicked on (cycles through them with each click)
	- also shows arrows towards related entities when hovering over it
	- Examples for notifications
		- enemy gets visible
		- character has been tagged (with reason)
		- enemy stood on your trap
		- you stood on enemy trap

## v0.0.8
- try hosting a dedicated server that handles connections
- if that works, create lobby browser
- if that works, try hosting the game on a website

## From playtest
- dropping an item makes color weird on nodes you can go on
- moving characters should have indicator on top rowd
- enemies disappear for a second when moving through own character
- items should have tooltip what they do
- make flag pole be in center of tile
- give preview of where climbing is possible without needing ability to move there right now
- AI flees from ally towards its own territory, even though own character is closer to the center than it. It should go further into enemy territory
- mark nodes in neutral territory with enemies on them not as passable/green

## Unsorted
- give everyone names
- turn counter and display
- Improve performance for far away pathfinding or disable, just find a solution for the lag spikes
- Lobby: Back to Menu Button
	- with proper server stop as host
	- and server disconnect as client
	- send message to others in lobby that player left
- more general modifier system
	- modifiers have a duration and effect, name, description, icon
	- move jail time to modifier
	- add ui for modifiers
- Rework hover pathfinding
	- Hover on unreachable node = no path preview
	- Hover on node with !canStandOn = red path preview
	- Hover on node within possible moves = green path preview
	- Hover on reachable node outside possible moves = yellow path preview
	- Cache paths (forever since they can never change atm)
	- Path preview max distance: If distance is bigger take node in that direction that is at max distance and show path to there
	- Clicking on yellow path moves as far as possible

## Gameplay
- Mode where flags are carriable
	- make a framework for carryable entties/items
	- certain characters can carry it
	- impassable zones moves with carried flag
	- if character holding flag gets tagged = game over, no matter where
	- win game when flag is back home
- Pick up Flag (requires inventory system)
	- characters can now enter flag zone
	- characters in flag zone are "disabled" for the whole turn they were in
	- "disabled characters" cannot tag enemies
	- flag can be picked up when moving on that node for a cost
	- character can move with impairment with flag
	- flag zone moves with character holding flag
	- character holding flag can be tagged by enemy to win the game
	- flag can be dropped whenever by character for a cost
- Rest ability (costs 10 AP, restores 10 stamina)
- Neutral items that refresh stamina or give modifiers
- Neutral items that can be picked up (requires inventory system)
- New game option with flag amount (up to 3). All need to be caught to win
- New game option capture target
	- Flag or King
	- If king is selected, both players have an additional "king" character who is very slow and cannot catch anyone. Goal is to move a character into enemy king.

## Characters
- Dogs need a nearby master to work
- more logic for dogs
	- dogs have a chance to not listen to commands and something else instead (random needs to be applied before sending to server so its synced)
	- can get distracted
- Jumping ability
	- to hop over fences
	- to hop over gaps
	- jumping ability 1 = hop over 1 tile gap, hop over 1 tile fence
- Horses
	- Rideable by humans
- Flying
	- Hawk
	- Can't tag or be tagged, fly at fixed height
	- Only give vision
- Neutral moving entities
	- Wolves
	- 1 sneaky wolf

## UI
- Minimap
	- shows tiles
	- shows current camera position
	- shows character positions
	- interactable to move camera
- Add (last seen x turns ago) to entities not visible but explored

## Maps
- Forest Generator:
	- elevated path towards building door (with stairs if necessary)
	- bridges when paths go over water
- Caste ruins:
	- inspired by ruine farnsburg
	- Mix of inside and outside areas
- Brutalist structure:
	- non-realistic concrete structures
	- hard edges
	- stairs
	- many layers
	- inspired by old video games
- Valley:
	- High elevation on both sides where players start
	- River in the low valley in the middle neutral area
	- Some bridge crossings over the river
	- Some cliffs in the elevation
- Farm:
	- Many crop fields with paths and/or tree lines between them
	- Crops that can be moved through but reduce vision (i.e. corn)
	- Big farm building somewhere in neutral area
- Dungeon:
	- inspired by fallout tactics, binding of isaac
	- just random rooms stitched together
- MegaRandom:
	- just repeats different world modifiers from other generators
	- some restrctions (i.e. in first step just terrain modifiers, then entity modifiers, then buildings, etc.)

## Skills
- Simply skills to a simple 3-star system. Each character can have 0 - 3 stars on a skill. 0 means unable
- List of suggested skills:
	- Speed
		- 0 = unable to move
		- 1-3 = different base speed
	- Climbing
		- 0 = cant climb anything
		- 1 = can climb only up to basic climbability
		- 2 = can climb only up to intermediate climbability + small cost discount
		- 3 = can climb everything + cost discount
	- Swimming
		- 0 = cannot enter water nodes
		- 1 = default swim
		- 2 = cost discount on swim
		- 3 = big cost discount on swim
	- Jumping
		- 0 = cannot hop/jump anything
		- 1 = can drop/hop up to 1
		- 2 = can drop/hop up to 2
		- 3 = can drop/hop up to 3
	- Vision
		- 0 = no own vision/blind
		- 1 = small vision range
		- 2 = medium vision range
		- 3 = big vision range
	- Interaction
		- 0 = cannot hold items, cannot use items, cannot interact with doors
		- 1 = can hold+drop items
		- 2 = +can use items
		- 3 = +can use doors
	- Some skill that defines movement on slopes (disabled/hidden when speed = 0)
		- 0 = can not move on slopes 
		- 1 = can only move on stairs with slope 1
		- 2 = can move on all kind of nodes with altitude difference of max 1, stairs up to 2
		- 3 = can move on all kind of nodes with altitude difference of max 2, stairs up to 3
- Then characters can additionally have passives with any effect

## Bot AI
When trying to tag an enemy inside the own territory, currently the characters just chase the tag target, which makes it kind of easy to get away by just running away. It would make sense to have a job/rule, that defenders that are currently closer the own flag than the tag target, (may) try to instead go in between the flag and the tag target. Alternatively, or additionally, there could also be a job/rule, that if multiple characters are assigned to tag someone, only 1 is a chaser, and the other ones try to block path / surround somehow, instead of all blindly chasing.

## Remove Game Setup "Character Spawns"
Solve charachter spawns with node tags. Map generators tag all possible character spawn nodes with "CTF_SPAWN". CTF then spawns characters only on those, depending on the half.