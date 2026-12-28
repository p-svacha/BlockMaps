Todo's for [[Capture The Flag]].

## Flag rework
Reaching the flag is only the first part of winning, the second is bringing it home.
- The flag is picked up like a normal item
	- The flag zone disappears as soon as an enemy picks up the flag
	- The flag is visible on the character that carries it (see visual effects in Items)
	- The owner of the flag gets a red notification
- The game is won as soon as the carrier is back in neutral territory
- When the carrier is tagged, the tagger gets the flag
	- If the tagger already has an item, that item is dropped on their tile, or the closest free one (needs a general function)
	- If the tagger has interaction 0, the flag is dropped as an item instead
	- An enemy that picks it up again is the new carrier
- When a character holds their own flag, a countdown of 2 turns starts
	- Until then, they can place it anywhere in their own territory. When the countdown runs out, it is placed automatically
	- This creates a new flag zone
	- The own flag can't be dropped or swapped, only placed (else the countdown could be restarted forever)
- New modifier for all allied characters that are inside of the new flag zone: can't tag enemies
	- They can still move inside of the zone (else they would be stuck)
	- Removed after 2 turns, or when leaving the zone
	- If still in the zone after that, they are teleported to the closest passable tile outside
- Bots: take the flag, run home, hunt the carrier, pick up and place the own flag
- The carrier is not slower and not always visible for the enemy. Check in the playtest if that feels right

## List of items
- **Active**: Items that can be activated any time
	- **Consumables**: Foods/Drinks for instant stamina & AP regeneration, maybe other lasting effect, free to use
		- Energy-Drink: +10 AP
		- Dog treat: usable by dogs only, +5 stamina, "Motivated" for 5 turns (speed +1, stamina +1)
	- **Utility**: Items with a unique effect, cost AP to use
		- Recall-Whistle: Usable only by humans. Choose a friendly dog to instanly teleport nearby.
		- Tag-Gun: Tag any opponent in your territory with direct line of sight
		- Sledgehammer: Destroy any (non-character) adjacent entity or wall column
		- Get-out-of-jail-card: Usable while in Jail to instantly break free
- **Passive**:
	- **Equipment**: Items that are worn by the character and visible.
		- Spyglass: vision +1, see invisible entities
		- Water helmet: stamina +1
		- X-Ray: see EVERYTHING in vision range (through entities, through walls)
			- This should go with a framework change. The framework should offer a VisionMode for entities. Either "Raycast" or "Full". Raycast is the current system. Full would just make everything in range visible (aoe2 style). The item modifier would then simply change the vision mode of the character.
- **Placeable**: Items that are placaeble in the world (standard place logic like editor with collision rules)
	- **Traps**: 2x2 items, invisible to the opponent, trigger an effect when they step on it
		- Catapult trap: Victim gets catapulted towards their direction ~40 tiles.
		- Slime trap: Apply "slimed" modifier: -1 to all skills (but not below 1 from this)
	- **Utility**: items, lasting for x turns
		- Camera: Gives a medium amount vision around it for 5 turns
		- Scanner: Flying, Gives a huge amount of vision around it for 1 turn
		- Wall: 1x4 Wall entity fully blocking the area
- **Companion**: Neutral characters that can be activated to become part of your Temperature
	- **Robots**: Characters with battery life (BL) instead of stamina, depletes (-5) instead of regenerates each turn. Disappear when battery is empty
		- Little Robot: Low stat character with 100 BL
- Effects from traps and guns are interchangeable and a trap & gun can be created for each effect theoretically. Add where it makes sense and feels fun

## Items
- Items should be able to spawn on water nodes to give an additional reason to go into water
- Add a new dropdown in Game setup for item frequency: None, Low, Medium (default), High, Very High
	- min, max is removed by a constant given by this frequency. current is medium
- give items a visual effect
	- consumable effect (maybe throw item in air and then back on to character)
	- passive effect (visual permanent effect on character)
		- here generally it probably makes more sense to bind a visual effect to a modifier and give modifiers visual effects too
	- use effects based on item
- Node tag support
	- Map generator can tag nodes as CTF_ITEMSPAWN_{groupid}
	- {groupid} can be anything
	- The CTF map generator will then look at every node with tag CTF_ITEMSPAWN and group them by {groupid} and spawn 1 item per group.
	- For example if you want a room to always spawn an item, tag all nodes in the room with CTF_ITEMSPAWN_room05
	- Or if you want that a specific node always has an item, just give it a unique groupid

## Readability / Feedback
- make it clearer when a character was "last seen" as opposed to currently visible
	- currently displayed by transparency
	- maybe add additional effect (maybe "(last seen") behind name or so)
- There needs to be more feedback when certain things happen
- Sound when a new phase starts
- [[Notification|Notifications]]:
	- sound when a new one arrives
- It should be somehow possible to see the navmesh of the selected characters (not full debug mode like in editor, but something that looks readable and just simply shows how the current character can move through the explored tiles. Mostly important to see what the current character can climb, jump, hop, vault, etc.)
	- Maybe this already works with the pathfinding line that shows the path to the hovered tile
- Hovering a character should highlight them in the top character panel and show the character name in the hover info
- The character label (name above character) should have an outline to make it more readable
- The notification arrow showing where the relevant thing is, if the thing is a character, should be above the character (so it points onto the character). Currently its on the character pointing downwards, whcih looks a bit weird.

## Sound
- Check if standard AudioManager template from other projects fits here
	- Spatial sound might be relevant here (where does a sound come from)


## Multiplayer
- only needed for LAN atm
- Once playtested it a long time ago with current code, and it surprisingly worked for a full LAN game
- Add a desync-fixer (recognizing it already works)
- Notifications probably don't need sync as they are player-situation specific and can run local
- Semi-Simultaneous works very well. Playtest Simultaneous too, only add a "Turn-Based" mode if it is still needed

## From playtest
- moving characters should have indicator on top rowd
- enemies disappear for a second when moving through own character
- make flag pole be in center of tile, maybe change it more to something like a banner
	- Currently its not always clear which the flag is on because pole is in the corner
- give preview of where climbing is possible without needing ability to move there right now
- mark nodes in neutral territory with enemies on them not as passable/green

## Unsorted
- Improve performance for far away pathfinding or disable, just find a solution for the lag spikes
- Rework hover pathfinding
	- Hover on unreachable node = no path preview
	- Hover on node with !canStandOn = red path preview
	- Hover on node within possible moves = green path preview
	- Hover on reachable node outside possible moves = yellow path preview
	- Cache paths (forever since they can never change atm)
	- Path preview max distance: If distance is bigger take node in that direction that is at max distance and show path to there
	- Clicking on yellow path moves as far as possible

## Gameplay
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
- The hover info showing surface and speed, should also show entities on nodes that slow down speed (i.e. grass)

## Maps
- Make the maps more interesting in general, with more work on the map generators
- Buildings should have more than one room
- Forest Generator:
	- elevated path towards building door (with stairs if necessary)
	- bridges when paths go over water
	- remove elevated part of roofs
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
- Hide movement skills when speed = 0
- Vaulting: jump over gaps (needs new jumping transition, pathfinding support)
- Characters can additionally have passives with any effect
- Rename "Stamina" skill to "Endurance"

## Movement
- Hopping should be a bit quicker

## Bot AI
- When trying to tag an enemy inside the own territory, currently the characters just chase the tag target, which makes it kind of easy to get away by just running away.
	- It would make sense to have a job/rule, that defenders that are currently closer the own flag than the tag target, (may) try to instead go in between the flag and the tag target.
	- Alternatively, or additionally, there could also be a job/rule, that if multiple characters are assigned to tag someone, only 1 is a chaser, and the other ones try to block path / surround somehow, instead of all blindly chasing.
- Bots should be able to use doors. Characters that can interact with doors should not see doors as an obstacle, and simply use the door ability on their way.
- Bots should be able to use more abilities (not just jail), goes hand in hand with other to-do's
- Dogs currently pick up items they will never use, clogging up their item space.
	- Maybe characters should ignore items they can not use because of interaction skill

## Remove Game Setup "Character Spawns"
- Add 2 new options to game setup option "character spawns":
	- By Map: 
		- Solve charachter spawns with node tags. Map generators tag all possible character spawn nodes with "CTF_SPAWN". CTF then spawns characters only on those, depending on the half.
			- Also port desert gen to this system
		- Every map gen for CTF needs to support this
	- Back row:
		  Each character starts on a random node in the backmost row (jail zone)