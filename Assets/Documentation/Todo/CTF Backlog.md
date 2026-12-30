Todo's for [[Capture The Flag]].

## Outside Match
- Instructions page or tutorial that explains the game

## Bugs
- "Not enough action points" even though 2 AP are shown and the action costs 2
	- The shown value is rounded: 1.96 AP is shown as 2. Many steps can also add up to 1.9999 instead of 2
	- Same for energy
- The automatic vision cutoff should start as soon as the selected character reaches a node inside a building, not only when they stop moving
- In semi-simultaneous mode, notifications should be removed at the end of each phase, not only at the end of the turn

## List of planned items
- Note: The categories here don't necessarily have to match the technical categories in the game. This is just for sorting.
- **Active**: Items that can be activated any time
	- **Consumables**: Foods/Drinks for instant energy & AP regeneration, maybe other lasting effect, free to use
		- **Dog treat**: (rare) consumable by dogs only, +10 energy, applies "Zoomies" for 2 turns
	- **Utility**: Items with a unique effect, cost AP to use
		- **Whistle**: (rare) Usable only by humans. Choose any friendly dog to move 20 AP worth towards you without stopping (fixed path) and without spending energy.
		- **Sledgehammer**: (legendary) Destroy any (non-character) adjacent entity, wall column, fence piece (maybe also air node or block)
			- Needs a more general framework addition for destroying objects (with generic animation shattering model, see destruction in framework backlog)have
	- **Guns**: An item tape with a shared base logic. For 2 AP, can apply the guns effect to anyone in the users vision.
		- **Slime Gun:** (epic) Applies "Slimed" for 3 turns
	- **Throwables**: Apply their effect on/around the nodes they got thrown an, using the standard throw ability. Throwing these is 50% the cost compared to throwing other items.
		- **Smoke Bomb**: (rare) Creates a big smokey area around the target node. Everyone in the area has -2 Vision.
		- **Zauberläckerli:** (epic) When thrown at enemy dog, it gets converted for 2 turns.
		- **Scanner**: (rare) Explore ALL tiles (XRAY) and entities in vision range 13
			- Invisibles are revealed
			- Visibility should basically just be for a tick, so stuff gets explored and revealed, but doesnt stay visible.
	- **Companions**: spawns a new character when activated
		- **Robots**: Characters with endurance 0, interaction 2, climb 0, swim 0. They cannot consume things (passive), cannot rest, so can never regenerate energy and have limited lifetime AP to spend. Disappear when battery is empty or when jailed. (passive effects may be solved through permanent modifiers on a character in the character comp). Robots cannot tag enemies (passive)
			- **Speed Bot**: (epic)
				- Speed 3 Vision 2
			- **Scout Bot:** (epic)
				- Speed 1 Vision 3
- **Passive**:
	- **Equipment**: Items that are worn by the character and visible.
		- **name tbd**: (rare) Auto-used (not dropped!) when going to jail to instantly respawn next turn.
- **Placeable**: Items that are placaeble in the world (standard place logic like editor with collision rules)
	- **Traps**: 2x2 items, invisible to the opponent, trigger an effect when they step on it
		- **Catapult Trap:** (epic) Victim gets catapulted in the chosen direction (by placement rotation, NESW) ~40 tiles.
		- **Slime Trap:** (rare) Applies "Slimed" for 5 turns
		- **Conversion Trap**: (epic) applies "Converted" for 3 turns.
	- **Utility**: visible to opponent
		- **Camera** (common)
			- 1x1, no flat ground required, water allowed
			- Gives a medium amount (2 stars) vision around it for 5 turns
			- Visible to opponent
		- **Wall:** (epic)
			- 1x4 (height=6) Wall entity fully blocking the area
			- does not requier flat land
			- not flat top so it's clear that it isn't climbable
			- does nothing except affect navmesh to block chokepoints
			- can be on water too
		- **Tent:** (spawns as part of map generator)
			- Big (4x3), one character can be inside at a time
			- Requires flat ground
			- Immune to tagging and more rest while inside, but no vision except the tent itself for the person outside
			- from outside it has the color of the occupier (gaia when none)

## Items
- New items spawn during the match (maybe every 10 turns, less than at start), with notification
- Add a new dropdown in Game setup for item frequency: None, Low, Medium (default), High, Very High
	- min, max is removed by a constant given by this frequency. current is medium
- give items a visual effect
	- general consumable effect (maybe throw item in air and then back on to character)
	- use effects based on item (camouflage cloak could need one for example, maybe just simple particle thingy)
- Node tag support
	- Map generator can tag nodes as CTF_ITEMSPAWN_{groupid}
	- {groupid} can be anything
	- The CTF map generator will then look at every node with tag CTF_ITEMSPAWN and group them by {groupid} and spawn 1 item per group.
	- For example if you want a room to always spawn an item, tag all nodes in the room with CTF_ITEMSPAWN_room05
	- Or if you want that a specific node always has an item, just give it a unique groupid

## Modifiers
- Add visual effects to most modifiers
- New modifiers:
	- "Slimed": -1 to all skills, but not below 1 (from this)
	- "Zoomies": +1 to speed, +5 starting AP
	- "Converted": Controlled by opponent (fully changes actor in framework)

## Neutral Entities
Things in the world that are part of map generation, but can be interact with in an interesting manner
- Tent item could maybe already spawn as a pitched tent, and be usable from start, but also packable to carry as item

## UI / UX
- Small note next to the mouse when hovering a node that can't be reached because of a missing skill, like "Can't swim" or "Too steep"
	- Reuse the one that shows "Not flat" when placing a trap
- Click a door (or any [[Interactable]]) directly in the world to use it. Needs clear rules together with selecting and moving
- The hover info showing surface and speed, should also show entities on nodes that slow down speed (i.e. grass/shrub)
- Tooltip jumps on first frame after being shown sometimes
- Notification when a character in your vision activates a camouflage cloak
- Notification when enemy flag was placed again after they recovered it (even when out of sight, but only jump there if it visible)
- Warning when ending the turn (or phase) while a character still has all their AP, because they could rest
	- Not for characters with full energy
- Selected character panel
	- AP and energy bar must have the same length
	- Smaller text in the bars, maybe the cost in brackets instead of the arrow
	- Item slots above each other on the right side (carry on top, equipment below), the panel might need to be a bit higher
- Somehow have an indicator that shows if an opponent character you can currently see, sees your character
	- This includes a character with xray seeing an inivisible characters of yours, since xray is always visible anyway (glasses are visible))

## Movement & Skills
- Reduce the vision range of Vision 3 by 1 (14 to 13)
- Jump over gaps (needs new jumping transition type in framework, pathfinding support)
- Probably remove the Vaulting skill, all characters can hop the same height (2 up 4 down)
	- Replace it with a new non-movement skill, so there are 4 movement skills (Speed, Swimming, Climbing, Hiking) and 4 utility skills (vision, endurance, interaction, ?)
	- What could the new skill be?
		- Strength?
- Simplify the Interaction skill
	- 0: none
	- 1: hold, consume, drop, throw
	- 2: can use equipment, use items, interact world interactables, throw further
	- 3: cheaper item costs, longer item effects?, cheaper interactions, throw further, (maybe extra ability)
		- this one is still tbg together with the skill&character rework
- Make clear in the skill texts that Speed doesn't affect swimming, only the Swimming skill does
- Find another use for the Hiking skill or replace it, it feels a little underwhelming atm compared to others, which all have a clear use and strength.

## Characters
- Replace the Jumper with something more interesting
	- Maybe "Gunner": bonus with guns and immune to them (needs gun items)
	- Or maybe something along the lines of a "Builder"
	- Or more general someone who is good with items, maybe can craft random ones
	- Redunce standard human interaction to 2, and maybe new character could be only one with 3
	- Could also be tied to the new 4th utility skill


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
- Add 1 new options to game setup option "character spawns":
	- Back row:
		  Each character starts on a random node in the backmost row (jail zone)
- Add option "Item spawns" for item frequency
- Make constant for default/initial dropdown selections when entering game setup for the first time in a session
	- Map = Forest
	- Size = Standard
	- Item Frequency = Standard
	- Spawn = own territory
	- Mode = Semi-Simultaneous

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
-  Passive "scenting" ability for dogs