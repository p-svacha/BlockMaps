One player hosts, the other one joins with their IP. Only actions are sent, not the state: both games calculate the same match, starting with the same map.

- **Clock**: the host decides at which tick something happens. No game runs ahead of the host's clock, so everything happens at the same tick in both games. If the connection hangs, the game waits.
- **Races**: if two players want the same [[Node]], the first action that reaches the host wins. The other one is ignored in both games.
- **Desync**: when the two games are no longer the same. They compare themselves every second and show a [[Notification]] at the first difference. The exact difference is in the log.

Part of [[Capture The Flag]].
