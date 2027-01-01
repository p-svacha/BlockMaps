A modifier is an effect on a character in [[Capture The Flag]], shown next to the character panel.

- It can add or remove stars of [[Skills]], change the action points per turn, prevent the character from doing anything (jail, trapped) or from tagging, let them be tagged in neutral too (carrying the flag), or make them invisible or always visible to the opponent (see [[Vision]]). Always visible wins. It can also change how the character sees (X-Ray Glasses).
- A character that can't do anything also loses all action points that are left.
- It can also do something once, at the moment the character gets it, like giving energy, or taking them off the map (jail).
- It can do something when its turns run out, like moving out of the own flag zone.
- Added stars count before removed ones, and removing never lowers a skill below 1 star.
- It can show something on the character (see [[Attachment]]), like a bear trap around the feet or splashes of paint or slime all over the body. The opponent sees it too, so secret ones like Zoomies show nothing.
- It lasts for some turns or until it is removed. Turns are counted down at the start of the own turn.
- Getting the same modifier again restarts its duration and does the immediate effect again. Different ones add up.

Code: `Defs/ModifierDefs.cs` (all modifiers), `CtfCharacter.AddModifier()`
