How the characters of the computer opponent in [[Capture The Flag]] decide what to do. They act one after another, one [[Node]] at a time, and decide anew before every step.

- **Role**: attacker or defender, for a long time. Decides which rules a character has. Attackers that have nothing useful to do become defenders. There are always at least two defenders: if some are missing at the start of a turn (jail counts as gone), the attackers closest to the flag become some.
- **Rules**: one list, ordered by importance. The first rule that fits gives the character a job.
- **Job**: how to do something (go to a node, chase, flee...) and when it is finished. It keeps its target over several turns. It ends when it is finished or when a more important rule fits.

Characters that can tag someone right now always go first. If no rule fits at all, the character is stuck and goes to jail. After jail, they respawn at a random place, rather away from others.

Random things, like resting or changing the role, are decided once per turn and not with every step. The more tired a character is, the more likely they rest.

**Courage** decides how close an opponent must be to count as a threat. Characters who feel threatened look for a gap along the border, flee, or make a run for it: the bolder they are, the more often they run to a spot in opponent territory where nobody they see can get them next turn. Courage grows while staying in neutral and sometimes changes completely, so nobody can rely on it.

When going to a random place, characters prefer places away from their teammates, so they spread out. Attackers also prefer places away from opponents they see. That's how they find gaps, and pull away opponents who follow them.

**Flag**: attackers take the enemy flag whenever they can and run home on a short way with few opponents. They end their turn where nobody they see can easily get to, but take more risk each turn. Teammates stay around them. When an opponent has their own flag, everyone except attackers in enemy territory hunts them, no matter how far away, and defenders patrol along the border. They also chase and tag them in neutral. If it lies around, they get it. Then they bring it to a new place, away from neutral and from opponents they see.

**Items**: characters get items close by that their team has seen and that they can use, if the slot for it is free. How far they go changes every turn. If they happen to stand on one, they always pick it up. If the slot is already full, they sometimes swap for a rarer one. Each turn there is a chance that they use the item they carry as soon as it makes some sense:
- Food when enough energy is missing
- The cloak to sneak into opponent territory, or up on opponents in their own
- A [[Camera]] in front of their flag, in neutral or in opponent territory, but never in narrow places
- Traps on the way of an opponent: to them, to their flag or home with it. If they see nobody, defenders guess a way
- The [[Sledgehammer]] to break a wall, fence or door if the way to where they are going gets about one turn shorter, or to destroy an enemy camera or trap next to them

If a [[Mysberry Bush]] with berries is close, they go there too. They eat a berry directly if they want to use items this turn, else they pick one for later. They only eat the next one when the effect of the last one is over.

**Patrolling**: defenders mostly walk around between their flag and neutral, because everyone who steals the flag has to come through there. Sometimes they go anywhere else around the flag, or explore their territory.

**Defending**: one character chases an intruder. Up to two others cut them off: they wait on the way they guess, at the first [[Node]] they reach earlier. Usually that's the way to the flag, sometimes the one back home. If they can't get ahead, or just don't want to this turn, they chase too, but never more than three per intruder. If an intruder disappears, one searches and the others still guess their way for one turn.
If the intruder has the flag, two chase, and everyone who can get ahead blocks the way home, also attackers close to neutral.

If an opponent is in the flag zone, nobody can go after them. Defenders (and attackers close by) then spread out around the zone, most of them on the side to neutral, and wait. Each turn they stay or change their place, and some rather patrol. If there are other opponents, one character goes after each of them.

**Scavenging**: the Scavenger often searches for an item in opponent territory when they see nobody close.

**Doors**: characters open [[Door|doors]] on their way like everyone else. When fleeing from someone who can't use doors, like dogs, they sometimes close the door behind them.

In dev mode (button only shown in dev versions), the label shows role and job of each character. Hovering a character shows how they decided last: which rules didn't fit and why, and which one did. The console shows every new job.

Code: `AI/Rules/AIRules.cs` (the list), `AI/Rules`, `AI/Jobs`, `AI/AICharacter.cs` (decides for one character), `AI/AIPlayer.cs` (turn order, camera)
