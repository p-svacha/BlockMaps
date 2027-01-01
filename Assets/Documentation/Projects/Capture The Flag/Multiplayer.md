One player hosts, the other one joins with their IP. Only actions are sent, not the state: both games calculate the same match, starting with the same map.

- **Mode**: chosen in the lobby.
	- *Simultaneous*: both players act with all characters at the same time, with a countdown before each turn.
	- *Semi-Simultaneous*: each turn has 2 phases. In the Defend phase, both players act with the characters that start the turn in their own half of the map, then in the Attack phase with the others. A line shows the middle of the map. If nobody of both players can act, the phase is skipped.
- **Ending a turn**: can be taken back with the same button, as long as the other player hasn't ended theirs. The names of the characters that can act right now are yellow.
- **Clock**: the host decides at which tick something happens. No game runs ahead of the host's clock, so everything happens at the same tick in both games. If the connection hangs, the game waits. Own actions also start only when the host has answered.
- **Leaving**: possible any time, with Esc in a match or with "Back to Menu" in the lobby. The other player gets told. If the host leaves, the lobby is closed.
- **Races**: if two players want the same [[Node]], the first action that reaches the host wins. The other one is ignored in both games.
- **Moving**: the planned path is sent, and both games check each step with the real world while walking.
- **Desync**: when the two games are no longer the same. They compare themselves every second and show a [[Notification]] at the first difference. The exact difference is in the log.

Part of [[Capture The Flag]].
