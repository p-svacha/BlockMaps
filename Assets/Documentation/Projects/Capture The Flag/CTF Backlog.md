Todo's for [[Capture The Flag]].

### List of items
- **Active**: Items that can be activated any time
	- **Consumables**: Foods/Drinks for instant stamina & AP regeneration, maybe other lasting effect, free to use
		- Energy-Drink: +10 AP
		- Dog treat: usable by dogs only, +5 stamina, "Motivated" for 5 turns (speed +1, stamina +1)
	- **Utility**: Items with a unique effect, cost AP to use
		- Recall-Whistle: Usable only by humans. Choose a friendly dog to instanly teleport nearby.
		- Tag-Gun: Tag any opponent in your territory with direct line of sight
		- Sledgehammer: Destroy any (non-character) adjacent entity or wall column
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
- Effects from traps and guns are interchangeable and a trap & gun can be created for each effect theoretically.

## Items
- Items should be able to spawn on water
- Add a new dropdown in Game setup for item frequency: None, Low, Medium (default), High, Very High
 - Pictures for the traps
- give items a visual effect
	- consumable effect (maybe throw item in air and then back on to character)
	- passive effect (visual permanent effect on character)
		- here generally it probably makes more sense to bind a visual effect to a modifier and give modifiers visual effects too
	- use effects based on item
- make items work in multiplayer
- make items work with bots
- In menu when clicking on item slot, make sure the item name is capitalized (CapitalizeFirst())

## Readability / Feedback
- make it clearer when a character was "last seen" as opposed to currently visible
	- currently displayed by transparency
	- maybe add additional effect (maybe "(last seen") behind name or so)
- There needs to be more feedback when certain things happen
- Notifications:
	- Messages that appear for a player on certain triggers
	- Messages can have related entities or nodes, that the camera jumps to when clicked on (cycles through them with each click)
	- also shows arrows towards related entities when hovering over it
	- Examples for notifications
		- enemy gets visible
		- character has been tagged (with reason)
		- enemy stood on your trap
		- you stood on enemy trap
- It should be somehow possible to see the navmesh of the selected characters (not full debug mode like in editor, but something that looks readable and just simply shows how the current character can move through the explored tiles. Mostly important to see what the current character can climb, jump, hop, vault, etc.)
	- Maybe this already works with the pathfinding line that shows the path to the hovered tile
- Hover info should show item name when hovering an item (both in item form and placed like armed traps)
- Own placed traps should not be transparent

## Jail
- Some ideas for how jail could work differently, experiment with what feels best:
	- Jail could be a "magical place", more like a concepts, where jailed characters are not actually on the map anymore, but instead removed completely from the map until they respawn. No jail zone needed then
		- Respawn could either be a random, or a chosen place on the very back row of the map.
	- Jail zone could be the complete backmost row of nodes.

## Sound
- Check if standard AudioManager template from other projects fits here
	- Spatial sound might be relevant here (where does a sound come from)


## Multiplayer
- Once playtested it a long time ago, and it surprisingly worked for a full game
- Find issues with current netcode
- Find desync-recognizer and desync-fixer
- Test multiplayer again with new netcode
- Sync abilities and item actions (use, drop, swap, pick up, effects, etc.)
- Change how multiplayer works
	- Currently its fully simultaneous, which means that it often matters who is quicker to move characters, and that there can be "races", which doesn't feel right for a turn based tactics game. But I still want some kind of simulatenous turns to minimize time, where one player simply has to wait for the other.
	- New proposal: 2-phase simulatenous turns:
		- 1. phase. Both players can act with all defensive characters (characters in own half (real half, including half of neutral territory))
		- 2. phase: Both players can act with all offensive characters (in enemy map half)
		- Like this there should be almost no "race" conflicts while still having simultenous turns, since both players move characters in opposing halfs.

## Multiplayer Servers
- try hosting a dedicated server that handles connections
- if that works, create lobby browser
- if that works, try hosting the game on a website

## From playtest
- moving characters should have indicator on top rowd
- enemies disappear for a second when moving through own character
- make flag pole be in center of tile
- give preview of where climbing is possible without needing ability to move there right now
- AI flees from ally towards its own territory, even though own character is closer to the center than it. It should go further into enemy territory
- mark nodes in neutral territory with enemies on them not as passable/green

## Unsorted
- turn counter and display
- Improve performance for far away pathfinding or disable, just find a solution for the lag spikes
- Lobby: Back to Menu Button
	- with proper server stop as host
	- and server disconnect as client
	- send message to others in lobby that player left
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
- The hover info showing surface and speed, should also show entities on nodes that slow down speed (i.e. grass)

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
- Bots should be able to use items.
	- If they are not doing something important and see an item, they should go pick it up.
	- They should also use items when it makes sense.
	- Bots should generally use items very often, rather than not use them, even if it is not optimal. It's probably just more fun if the bot uses items often.
	- Some items may require a new job. i.e. for camouflage cloak it would probably make sense to use it almost always immediately and just bolt into enemy territory.
- Bots linger in neutral too much if they see enemies. They should be a bit more bold going into enemy territory, especially when they dont see any enemies (cancel linger job), or if they can reach a spot in enemy territory that cant be reached by enemies they see
- Bots seem to always go back to neutral when they can and see enemies in opponent territory
	- This a little boring/predictable, sometimes they should make a run for it
		- Obviously not if they would instantly get caught,
- Bots tend to clump together when enemies are nearby in neutral zone sometimes (maybe by chance). Most around center of map, they seem to be very rarely at map edges
	- Spreading out generally makes sense in this game, especially when attacking. Maybe when attacking or especially when in neutral spots, characters should tend to spread out across the map.

## Remove Game Setup "Character Spawns"
- Solve charachter spawns with node tags. Map generators tag all possible character spawn nodes with "CTF_SPAWN". CTF then spawns characters only on those, depending on the half.
	- Also port desert gen to this system