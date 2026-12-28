One player hosts, the other one joins with their IP. Only actions are sent, not the state: both games calculate the same match, starting with the same map.

- **Mode**: chosen in the lobby.
	- *Simultaneous*: both players act with all characters at the same time, with a countdown before each turn.
	- *Semi-Simultaneous*: each turn has 2 phases. First both players act with the characters that start the turn in their own half of the map, then with the others. A line shows the middle of the map. If a player has nobody to act with, they don't have to end the phase.
- **Clock**: the host decides at which tick something happens. No game runs ahead of the host's clock, so everything happens at the same tick in both games. If the connection hangs, the game waits.
- **Races**: if two players want the same [[Node]], the first action that reaches the host wins. The other one is ignored in both games.
- **Desync**: when the two games are no longer the same. They compare themselves every second and show a [[Notification]] at the first difference. The exact difference is in the log.

Part of [[Capture The Flag]].
