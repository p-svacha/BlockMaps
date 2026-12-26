Ideas for [[Capture The Flag]].

## Gameplay
- Make flags carriable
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
