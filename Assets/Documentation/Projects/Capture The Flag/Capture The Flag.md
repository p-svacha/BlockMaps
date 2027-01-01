Turn-based 1v1 tactics game, singleplayer or multiplayer (P2P). Two teams of 8 on an unexplored random map. Bring the enemy flag to your own territory to win.

- **Territory**: a [[Zone]] per player with a neutral area between. Opponents in your territory can be tagged and go to jail. In neutral, only flag carriers can be tagged.
- **Jail**: jailed characters are not on the map for 5 turns. Then the player chooses a [[Node]] on the backmost row of their territory to respawn on, else it is a random one. A double click on the character starts choosing, and ending the turn before gives a warning. They can act again in the next turn.
- **[[Flag]]**: an [[Item]] that is picked up like any other and visible on the character that carries it. The game is won when the carrier ends a move in their own territory. If they get tagged before, the tagger gets the flag.
- **Placing the flag**: when the opponent loses the flag, it is dropped (tipped over). Its team has 2 turns to pick it up and place it somewhere in their territory, else it is placed automatically at the closest possible place. The time starts again only if the opponent takes it again. The flag zone around the new place must fit completely into the territory. Characters that are inside of it can't tag, and are moved out after 2 turns if they haven't left.
- **Flag zone**: a [[Zone]] around each flag. The own team can't enter it. It disappears when an opponent takes the flag, and comes back once the flag has a new place. The opponent sees it as soon as they have seen the flag.
- **Flag buttons**: in the top row, they move the camera to where you have last seen a flag. The one of the enemy flag is there once you found it. The own one is red while the flag is not placed.
- **Characters**: humans and dogs with different [[Skills]]. This type of a character decides about a few things, like who can eat a [[Dog Treat]]. The game setup decides where in their territory they start: around the flag, anywhere, or on the backmost row. Only good swimmers can start on [[Water|water]].
- **Action points**: 10 per turn. Each spent point also costs energy, which regenerates slowly. Both are rounded to one decimal after every action, so what is shown is exactly what is left. Ending the turn while someone could still rest gives a warning.
- **Moving**: hovering a [[Node]] shows the path there. White is what the selected character walks with a right click (holding and dragging rotates the camera instead), yellow needs more turns, red means someone is already there. The path only uses what your team knows ([[Actor Memory]]). If something unknown is in the way, like a closed [[Door]] or an enemy [[Camera]], the character stops in front of it and only pays for the way walked.
- **Vision Preview**: a button, or hold Left Alt. Hovering a [[Node]] shows what the selected character would see from there. If nobody is selected, hovering an own character shows what they see right now. Hovering a character in the top row or an own [[Camera]] always does. Everything else is drawn as fog of war, see [[Vision]].
- **Sight lines**: moving dashed lines show who sees whom right now, from the eyes to the character that is seen. They are about the character you hover (also its picture or a [[Notification]] about it), else the selected one: for an opponent all your characters they see, for your own all opponents that see them. Only for opponents you see, so no line doesn't mean that nobody sees you.
- **Stop On Sight**: a button. While it is on, a moving character stops at the next [[Node]] when they spot a new opponent or an enemy trap or [[Camera]] (exactly when the [[Notification]] comes). The rest of the way costs nothing. They also stop when something new blocks their way, with or without the button.
- **[[Ability|Abilities]]**: everything a character can do besides moving, like opening doors.
- **[[Modifier|Modifiers]]**: temporary effects on characters, like being in jail.
- **[[Item|Items]]**: each character can carry one, and wear one as equipment.
- **[[Mysberry Bush]]**: grows berries with random effects, only in forests.
- **[[Notification|Notifications]]**: tell the player what happened, like an opponent being spotted.
- **[[Bot AI]]**: decides what the characters of the computer opponent do.
- **[[Multiplayer]]**: two players in the same network.

Todo: [[CTF Backlog]]
