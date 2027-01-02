A notification tells the player in [[Capture The Flag]] that something happened. They are listed on the right side of the screen, the newest at the bottom.

- The color shows if it is good (green), neutral (yellow) or bad (red), the icon what it is about.
- **Hover** shows the text, an arrow to where it happened and the sight lines of the character it is about, **left click** moves the camera there (and selects the character if it is about an own one), **right click** removes it.
- New ones slide in and flash. Bad ones also let the edges of the screen glow red.
- The list is cleared when the turn or phase is over (in [[Multiplayer]] once both players have ended it). What happens after ending it yourself stays until the end of the next one. The one about respawning also goes when the character is back, and when the list is full, the oldest one goes. The button "Notifications" shows all of the match.
- "Enemy spotted" leads to where the opponent was last seen, so it follows them as long as they are visible, but never gives away where they went afterwards.
- Clicking the one about respawning directly starts choosing the tile. It has no arrow.
- An opponent entering your flag zone or taking your flag is a red one, each time.
- When your flag carrier is tagged, a red one says that you lost the enemy flag, instead of the normal one for tagged characters.
- When an opponent destroys your [[Camera]] or trap with a [[Sledgehammer]], a red one says so and leads to where it was. Anything else you see getting destroyed, like a tree or a wall, is a yellow one. They never tell who it was. What you destroy yourself has none.
- A yellow one tells when an opponent you see consumes an [[Item]] or uses a Camouflage Cloak. It names the item, but not what a [[Mysberry]] did.
- A yellow one tells when the time of your [[Camera]] has run out, or of an enemy one that you see.
- Finding the enemy flag is a green one, again each time it has a new place.
- Getting your flag back is a green one. If it is placed automatically, there is a yellow one.
- "Enemy spotted" (one eye) comes once in the player turn and once in the NPC turn for each opponent, but not if they were only out of sight for a moment and didn't move.
- "Enemy has spotted" (two eyes) means that a visible opponent sees your characters too, and names them. It comes again with every new name, but not for characters that were already seen when the turn started. It names everyone who was spotted since the turn started or since you removed the last one with a right click, and everyone the opponent sees right now. Opponents you don't see are never told.
- Yellow ones tell when you see an enemy trap or [[Camera]] for the first time, when an opponent you see turns invisible (it leads to where that happened), and when the enemy placed their flag again (it only leads there if you see it).
- There is only one of these two for each opponent, a new one replaces the older one. In your flag zone, only the red one comes.

Code: `Defs/NotificationDef.cs` (all kinds), `CtfMatch.AddNotification()`, `UI/Match/UI_Notification.cs`
