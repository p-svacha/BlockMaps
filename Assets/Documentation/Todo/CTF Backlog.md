Todo's for [[Capture The Flag]].

## List of planned items
- **Active**: Items that can be activated any time
	- **Consumables**: Foods/Drinks for instant stamina & AP regeneration, maybe other lasting effect, free to use
		- Dog treat: usable by dogs only, +5 stamina, "Motivated" for 5 turns (speed +1, stamina +1)
		- Banana: +10 Stamina, +1 Endurance for 5 turns
	- **Utility**: Items with a unique effect, cost AP to use
		- Whistle: Usable only by humans. Choose to move 20 AP worth towards you without stopping (fixed path)
		- Tag-Gun: Tag any opponent in your territory with direct line of sight
			- gun item should be a general base (similar to how traps work), so other guns with other effects can be added
			- needs visual effect
		- Sledgehammer: Destroy any (non-character) adjacent entity, wall column, fence piece (maybe also air node or block)
			- Needs a more general framework addition for destroying objects (with generic animation shattering model)
		- Get-out-of-jail-card:
			- Usable while in Jail to instantly break free
			- not dropped when tagged
		- Scanner
			- Explore ALL tiles and entities in vision range 20
			- opponent characters are revealed too (last known position updated)
			- needs same foundation as X-RAY
			- basically vision is just changed to have huge range and "Full" mode for a tick, and then back to normal. or at least that's the effect it should have
- **Passive**:
	- **Equipment**: Items that are worn by the character and visible.
		- Spyglass: vision +1, see invisible entities
		- X-Ray: see EVERYTHING in vision range (through entities, through walls)
			- This should go with a framework change. The framework should offer a VisionMode for entities. Either "Raycast" or "Full". Raycast is the current system. Full would just make everything in range visible (aoe2 style). The item modifier would then simply change the vision mode of the character.
- **Placeable**: Items that are placaeble in the world (standard place logic like editor with collision rules)
	- **Traps**: 2x2 items, invisible to the opponent, trigger an effect when they step on it
		- Catapult trap: Victim gets catapulted towards their direction ~40 tiles.
		- Slime trap: Apply "slimed" modifier: -1 to all skills (but not below 1 from this)
	- **Utility**: items, lasting for x turns
		- Camera
			- Gives a medium amount vision around it for 5 turns
			- Looks like a giraffe statue
			- Visible to opponent
		- Wall: 1x4 (height=6) Wall entity fully blocking the area
			- does not requier flat land
			- not flat top so it's clear that it isn't climbable
- **Companion**: Neutral characters that can be activated to become part of your team
	- **Robots**: Characters with battery life (BL) instead of stamina, depletes (-5) instead of regenerates each turn. Disappear when battery is empty
		- Little Robot: Low stat character with 100 BL
- **Flag hint**: An item that somehow shows where the opponent flag is (exact design open)
- Effects from traps and guns are interchangeable and a trap & gun can be created for each effect theoretically. Add where it makes sense and feels fun

## Items
- Add a new dropdown in Game setup for item frequency: None, Low, Medium (default), High, Very High
	- min, max is removed by a constant given by this frequency. current is medium
- give items a visual effect
	- consumable effect (maybe throw item in air and then back on to character)
	- passive effect: add models to more modifiers, like shoes for Running Shoes (see [[Attachment]])
	- use effects based on item
- Node tag support
	- Map generator can tag nodes as CTF_ITEMSPAWN_{groupid}
	- {groupid} can be anything
	- The CTF map generator will then look at every node with tag CTF_ITEMSPAWN and group them by {groupid} and spawn 1 item per group.
	- For example if you want a room to always spawn an item, tag all nodes in the room with CTF_ITEMSPAWN_room05
	- Or if you want that a specific node always has an item, just give it a unique groupid

## UI
- Click a door (or any [[Interactable]]) directly in the world to use it. Needs clear rules together with selecting and moving
- The hover info showing surface and speed, should also show entities on nodes that slow down speed (i.e. grass/shrub)

## Movement & Skills
- Hide movement skills when speed = 0
- Vaulting: jump over gaps (needs new jumping transition type in framework, pathfinding support)
- Rename "Stamina" skill to "Endurance"


## Maps
- Make the maps more interesting in general, with more work on the map generators
- Port
	- many containers
	- water part
	- bigger halls
	- open spaces
	- reference: PUBG Erangel - Georgepol container port
- Caste ruins:
	- inspired by ruine farnsburg
	- Mix of inside and outside areas
- Brutalist structure:
	- non-realistic concrete structures
	- hard edges
	- stairs
	- many layers
	- inspired by old video games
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

## Bot AI
- When trying to tag an enemy inside the own territory, currently the characters just chase the tag target, which makes it kind of easy to get away by just running away.
	- It would make sense to have a job/rule, that defenders that are currently closer the own flag than the tag target, (may) try to instead go in between the flag and the tag target.
	- Alternatively, or additionally, there could also be a job/rule, that if multiple characters are assigned to tag someone, only 1 is a chaser, and the other ones try to block path / surround somehow, instead of all blindly chasing.
	- Plan (next bot step, after the interactable entities in the [[Framework Backlog]]):
		- One chaser per intruder, two for a flag carrier. The others cut off the guessed way to the flag or back home, at a spot they reach first
		- Guessing the way is shared with placing traps
		- Tagging always comes first, only react to intruders that are seen or were just lost, sometimes chase anyway to stay unpredictable
- When the flag is stolen, are nearby bots should have highest priority to recover flag

## Game Setup
- Add "game mode" option
	- 2 options: Reach flag, bring flag home
	- bring flag home is current mode
	- with "reach flag", game ends when touching enemy flag (like it was in v0.0.7)
- Add 1 new options to game setup option "character spawns":
	- Back row:
		  Each character starts on a random node in the backmost row (jail zone)
- Add option "Item spawns" for item frequency

## Possible Future Ideas (not strictly planned)
- New game option with flag amount (up to 3). All need to be caught to win
- New game option capture target
	- Flag or King
	- If king is selected, both players have an additional "king" character who is very slow and cannot catch anyone. Goal is to move a character into enemy king.
- Minimap
	- shows tiles
	- shows current camera position
	- shows character positions
	- interactable to move camera
- Sound
	- Check if standard AudioManager template from other projects fits here
		- Spatial sound might be relevant here (where does a sound come from)