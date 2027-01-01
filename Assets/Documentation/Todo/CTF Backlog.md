Todo's for [[Capture The Flag]].

## General Game
- Instructions page or tutorial that explains the game
- Support multi-language with a clean setup
	- Add German
- Update repository readme section about game

## List of planned items
- Notes
	- The categories here don't necessarily have to match the technical categories in the game. This is just for sorting.
	- no-spawn means it shouldn't spawn in the default item spread step in the CTF map generation. because it is acquirable through another way
- **Consumable**
	- **Mysberry:** (consumable, common, no-spawn)
		- Only comes from Mysberry Bushes, also can't be scavenged
		- +2 AP + one random modifier for 2 turns. Each can always be rolled, even if it does nothing for the character:
			- Positive
				- Speed Berry: +1 Speed
				- Vision Berry: +1 Vision
				- Endurance Berry: +1 Endurance
				- Magic Berry: +1 to all skills
				- Energy Berry: +10 Energy once, the modifier only tells so
				- Invisibility Berry: invisible
				- X-Ray Berry: sees through walls and sees invisible things
			- Neutral
				- Tasteless Berry: no effect, the modifier only tells so
			- Negative
				- Slow Berry: -1 Speed
				- Blurry Berry: -1 Vision
				- Slime Berry: same effect and visuals as "Slimed"
				- Stun Berry: can't act
		- The modifier shows what you got, no notification needed
		- Have randomized color (does not coincide with their effect!)
- **Single-Use**:
	- **Utility**: Items with a unique effect, cost AP to use
		- **Whistle**: (rare) Usable only by humans. Choose any friendly dog to move 20 AP worth towards you without stopping (fixed path) and without spending energy.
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
- **Passive**
	- **Carried**: Items that work while being in the carry slot.
		- **name tbd**: (rare) Auto-used (not dropped!) when going to jail to instantly respawn next turn.
- **Equipment**
	- **name and design tbd**:
		- item that gives an ability with cooldown
			- The item has to remember the cooldown, not the character, else it could be passed around and used every turn
- **Placeable**: Items that are placaeble in the world (standard place logic like editor with collision rules)
	- **Traps**: 2x2 items, invisible to the opponent, trigger an effect when they step on it
		- **Catapult Trap:** (epic) Victim gets catapulted in the chosen direction (by placement rotation, NESW) ~40 tiles.
		- **Conversion Trap**: (epic) applies "Converted" for 3 turns.
	- **Utility**: visible to opponent
		- **Wall:** (epic)
			- 1x4 (height=6) Wall entity fully blocking the area
			- does not requier flat land
			- not flat top so it's clear that it isn't climbable
			- does nothing except affect navmesh to block chokepoints
			- can be on water too
		- **Tent:** (legendary, special, no-spawn)
			- Spawn as objects as part of map generation
			- Big (4x3), one character can be inside at a time
			- Requires flat ground
			- Immune to tagging and more rest while inside, but no vision except the tent itself for the person outside
			- from outside it has the color of the occupier (gaia when none)
			- if placed, can be packed up as seperate ability to gain item back

## Items
- give items a visual effect
	- general consumable effect (maybe throw item in air and then back on to character)
		- opponent would see that too, maybe with notification if seen?
	- use effects based on item (camouflage cloak could need one for example, maybe just simple particle thingy)
- Node tag support
	- Map generator can tag nodes as CTF_ITEMSPAWN_{groupid}
	- {groupid} can be anything
	- The CTF map generator will then look at every node with tag CTF_ITEMSPAWN and group them by {groupid} and spawn 1 item per group.
	- For example if you want a room to always spawn an item, tag all nodes in the room with CTF_ITEMSPAWN_room05
	- Or if you want that a specific node always has an item, just give it a unique groupid
	- Use in existing map generators
	- This doesn't replace the current system or frequency, but is rather an extension to it, and the two systems should work well together

## Modifiers
- New modifiers:
	- "Converted": Controlled by opponent (fully changes actor in framework)

## Neutral Entities
Things in the world that are part of map generation, but can be interact with in an interesting manner.
- **Tent**:
	- Spawns as a pitched tent, and is usable from start, but also packable to carry as item
	- Would spawn randomly in forest with low spawn rate (so on avg 1-2 on medium map, but not limits enforced for variety)
- Neutral characters like wolves (count as dogs)
	- would require a new "Neutral Turn", that is active  in both singleplayer and multiplayer AFTER player and NPC turn.
	- Wander randomly
	- Convert them for 5 turns when throwing any kind of consumable at them (10 if it is a treat or zauberläckerli)
- **Vending Machine**:
	- Can be interacted with to drop a random item on tile on front of it.
	- Cooldown of 5 turns.
	- small chance to spawn next to walls inside or outside shack in forest
		- Chance applied per shack
- **Mysberry Bush**:
	- Spawn randomly as part of normal foliage
	- 2x2, height 2 (hides dogs but not humans), thick bushes that block vision and movement, lowest point
	- Does not require flat land, but has a max altitude difference in its footprint of 1
		- this should be doable through a general rule in the framework Def
	- It grows a Mysberry every 3-10 turns, up to 3. They are clearly visible near the top of the model and have randomized colors (attachment?)
		- The timer stops at 3 and restarts when one is taken
		- Hovering shows how many there are
	- Spawns with 0-2 berries initially
	- When standing next to it, offers two abilities:
		- "Pick Berry": adds a Mysberry to the carry slot, not available when already carrying something
		- "Consume Berry": eats it directly from the bush, also possible while carrying something
		- Both:
			- Always shown, but not available when no berries on bush
			- Cost 2 AP
			- Require interaction 1
			- Reduce bush berries by 1
	- When the bush gets destroyed, its berries are gone too
	- Spawn rate maybe around 2 on average on a standard forest map, but no limits enforced for variety

## UI / UX
- Note for a missing skill also when it's needed on the way there, like climbing up a cliff (now only for the hovered node itself)
- Click a door (or any [[Interactable]]) directly in the world to use it. Needs clear rules together with selecting and moving

## Movement & Skills
- Jump over gaps (needs new jumping transition type in framework, pathfinding support)
	- With that, the Jumping skill could also be re-added
- Maybe remove "Hiking" skill alltogether and generalize slope to max 2, 3 stairs and remove rough terrian modifier
	- see how it currently plays first, maybe it's actually fun enough to stay
	- reasons
		- it doesn't have a character specialized in it
		- it has less identity than other skills
		- it would avoid those with hiking 1 getting stuck in maps
		- removing it would lead to a nice 3 utility skills + 3 movement skills


# Maps
- Forest map is in a really good place and should act as an example of how other maps should be
- Generally note down some points/rules/philosophy regarding map design:
	- Each map should have at least some opportunities for each specialist (water, climbables, fast surfaces and slow surfaces, interactables, etc.)
	- There should be a good balance between open areas and more narrow passages or chokepoints.
	- Verticality is very fun, but also makes things less readable. A nice balance should be struck here too.
	- Assymetry is allowed and even in encouraged. To me, exploration, discovery and variety is more important than full fairness or "competitiveness", it's a game for fun.
	- All the above points are just guidelines, not strict rules! Everything is allowed, each map should still have its own quirks and identity, the points above are just things that were confirmed to be fun on the forest map, but that doesn't mean other designs can't work too. Always experiment with different approaches and ideas.
## Map Generator General
- In all spawn types, as a general rule, try to spread them out a little
	- not sure what best way to implement is
		- ensure minimum distance? could lead to more errors
		- check different nodes per try and take the one furthest away from everyone so far? could work

## Forest
- add some shrubs, sparingly. Several on the same node make a thicket
- Add a new step, which adds tunnels between shacks (should be rare! avg 0-2 on standard  map size, but no enforced limits)
	- Tunnel floors is decided and the tunnel is then flat at this height
	- Both shacks get a stairs leading down to a cellar with that tunnel
	- The tunnel is then a straight connection between those cellars
	- Tunnel has a fixed height of 4
	- Tunnel walls and ceiling are solid blocks
	- Ceiling is just a solid block up until the terrain above
	- If tunnel intersects with terrain (because terrain gets low), that's fine, then there is just no ceiling
		- Acts as additional interesting path on the map
		- Maybe even add a chance to add a ladder at these points up to the terrain

## New Maps
- Settle for 1 new map type and try to make 2nd really good generator. Some ideas for new maps:
	- Quartier
		- Take some photos around my neighbourhood, and check what would be needed to make map in this style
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
		- just repeats different world modifiers and features from other generators
		- some restrctions (i.e. in first step just terrain modifiers, then entity modifiers, then buildings, etc.)

## Bots
- Add a way to let bot play vs bot and watch the match. Basically with vision toggle that is already in devmode, but also without devmode needing to be enabled. devmode would still be required to see the "thought process" tooltip behind bots.
	- Maybe this needs a general spectator feature, but I also don't wanna overengineer this, I think it should actually be possible with not too many changes, all the systems should be there

## Possible Future Ideas (not strictly planned)
- Random Events that can happen at the end of each turn in its own phase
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
- Tracking as the 8th skill (utility): characters leave footprints on the tiles they walk on, and characters with this skill see the ones of opponents
	- Only on tiles that the character sees anyway, so there are no separate vision rules
	- 0: none, 1: from the last turn, 2: from the last 3 turns, 3: from the last 6 turns
	- 3 for dogs ("scenting")
	- Must not crowd the map with too many footprints
- Dynamic Roster
	- Currently, there are exactly 8 characters that are always in play
	- With this feature, the character roster could be bigger
		- For example, Jumper could come back (especially when the new jumping transition is in)
	- New phase at start of the game (after map is generated, before you see it): Character selection
		- A new screen or window where you see all possible characters and all information about them
			- name, preview image, description (never visible atm), skills, height, unique abilities, etc.
		- You select 8 characters to start
		- The rest goes to the bench
		- When both players lock in, the game starts as usual and the CtfMapGenerator spawns everything
		- You don't see enemy selection
	- When someone goes to jail, they go to the bench
		- Jail cooldowns are then team-wide (player/actor-wide), not bound to characters
	- When a jail cooldown is over, you get the normal respawn ability like now, but you can also select WHO from the bench respawns
	- Energy works normal for benched characters, they regenerate it according to endurance every turn on the bench
		- This would probably have to go hand in hand with a small general energy/endurance nerf, because with more available characters it might lead to that everyone who respawns is alwaysat full energy
	- Still 8 characters in play (additional temporary ones like companions or converted units don't change anything related to this new feature, they can still just be additional ones)